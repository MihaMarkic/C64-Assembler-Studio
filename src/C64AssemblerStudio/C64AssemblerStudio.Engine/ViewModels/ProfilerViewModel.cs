using System.Collections.Frozen;
using C64AssemblerStudio.Core;
using C64AssemblerStudio.Core.Services.Abstract;
using C64AssemblerStudio.Engine.Exceptions;
using C64AssemblerStudio.Engine.Extensions;
using C64AssemblerStudio.Engine.Models.Profiler;
using C64AssemblerStudio.Engine.Services.Implementation;
using C64AssemblerStudio.Engine.ViewModels.Tools;
using Righthand.ViceMonitor.Bridge.Shared;

namespace C64AssemblerStudio.Engine.ViewModels;

internal enum InstructionType
{
	Normal,
	JumpToSubroutine,
	ReturnFromSubroutine,
}

// ReSharper disable once ClassNeverInstantiated.Global
public class ProfilerViewModel : NotifiableObject, IToolView
{
	public string Header => "Profiler";
	private readonly IUiServices _uiServices;
	public DebugOutputViewModel DebugOutput { get; }
	public RegistersViewModel Registers { get; }
	public bool IsCollecting { get; private set; }
	/// <summary>
	/// The amount of data collected so far, expressed in bytes. 
	/// </summary>
	public int CollectedData { get; private set; }
	public ProfiledApplication? ProfiledApplication { get; private set; }
	public string? ErrorText { get; private set; }
	private IProfilerStorage? _profilerStorage = null;

	public ProfilerViewModel(IUiServices uiServices, DebugOutputViewModel debugOutputViewModel,
		RegistersViewModel registersViewModel)
	{
		_uiServices = uiServices;
		DebugOutput = debugOutputViewModel;
		Registers = registersViewModel;
	}

	public void Init(IProfilerStorage profilerStorage)
	{
		ProfiledApplication = null;
		_profilerStorage = profilerStorage;
		_profilerStorage.CollectedData += ProfilerStorageOnCollectedData;
		CollectedData = 0;
		IsCollecting = true;
	}

	private void ProfilerStorageOnCollectedData(object? sender, ProfilerCollectedDataEventArgs e)
	{
		// event is from an unknown thread, execute on UI thread
		_uiServices.ExecuteAsync(UpdateCounters, e);
	}

	private void UpdateCounters(ProfilerCollectedDataEventArgs e)
	{
		CollectedData += e.Segment;
	}

	private CancellationTokenSource? _analyseProfilerDataCts;

	public async Task StopProfilingAsync()
	{
		await _analyseProfilerDataCts.CancelNullableAsync();
		_profilerStorage.ValueOrThrow().CollectedData -= ProfilerStorageOnCollectedData;
		IsCollecting = false;
		_analyseProfilerDataCts = new();
		try
		{
			ProfiledApplication = await AnalyseProfileDataAsync(_analyseProfilerDataCts.Token);
		}
		catch (Exception e)
		{
			DebugOutput.AddLine($"Analyse profiler data failed: {e.Message}");
			ErrorText = e.Message;
		}

		_profilerStorage = null;
	}
	
	public async Task<ProfiledApplication> AnalyseProfileDataAsync(CancellationToken ct)
	{
		ArgumentNullException.ThrowIfNull(_profilerStorage);
		if (Registers.PcRegisterId is null)
		{
			throw new ProfilerException("Could not determine PC register index");
		}

		var instructions = _profilerStorage
			.GetHistoryItemsChunksAsync(ct)
			.SelectMany(i => i)
			.Extends().GetAsyncEnumerator(ct);
		return await CreateApplicationAsync(instructions, ct);
	}

	public async Task<ProfiledApplication> CreateApplicationAsync(IAsyncEnumerator<ExtendedCpuHistoryItem> app,
		CancellationToken ct)
	{
		// number of different interrupt methods should be really low, no need to use HashSet here
		var interruptMethods = new List<ProfiledMethodBuilder>();
		var entryMethodBuilder = new ProfiledMethodBuilder();
		await CreateMethodAsync(app, entryMethodBuilder, interruptMethods, ct);
		// if (entryMethod is null)
		// {
		// 	throw new Exception("Couldn't analyse entry method");
		// }

		return new ProfiledApplication(
			 entryMethodBuilder.ToMethod(), 
			[.. interruptMethods
				.Select(b => b.ToMethod())
				.Where(m => m is not null)
				.ToFrozenDictionary(m => m.EntryAddress, m => m)
			]);
	}
	/// <summary>
	/// 
	/// </summary>
	/// <param name="source"></param>
	/// <param name="builder">Existing method builder in case it already exists and value are supposed to be merged.</param>
	/// <param name="interruptMethods"></param>
	/// <param name="ct"></param>
	/// <returns></returns>
	public async Task CreateMethodAsync(IAsyncEnumerator<ExtendedCpuHistoryItem> source,
		ProfiledMethodBuilder builder, IList<ProfiledMethodBuilder> interruptMethods, CancellationToken ct)
	{
		var instructionsBuilder = builder.Instructions;
		
		loop: while (await source.MoveNextAsync())
		{
			var (current, cycles) = source.Current;
			var instructionType = GetInstructionType(current.InstructionData.AsSpan());
			var instructionAddress = current.GetAddress(Registers.PcRegisterId!.Value)
				.ValueOrThrow("Couldn't determine instruction address");
			builder.EntryAddress ??= instructionAddress;

			instructionsBuilder.TryGetValue(instructionAddress, out var instruction);
			switch (instructionType)
			{
				case InstructionType.JumpToSubroutine:
					ProfiledMethodCallBuilder methodCallBuilder;
					if (instruction is null)
					{
						methodCallBuilder = new ProfiledMethodCallBuilder(instructionAddress, 1, cycles);
						instructionsBuilder[instructionAddress] = methodCallBuilder;
					}
					else
					{
						if (instruction is not ProfiledMethodCallBuilder value)
						{
							throw new Exception(
								$"Expecting ProfiledMethodCallBuilder at address {instruction.InstructionAddress:X} but got {instruction.GetType().Name}");
						}

						methodCallBuilder = value;
					}
					await CreateMethodAsync(source, methodCallBuilder.ProfiledMethodBuilder, interruptMethods, ct);
					break;
				case InstructionType.Normal:
					if (instruction is null)
					{
						instruction = new ProfiledNormalInstructionBuilder(instructionAddress, 1, cycles);
						instructionsBuilder[instructionAddress] = instruction;
					}
					else
					{
						instruction.Calls++;
						instruction.TotalTime += cycles;
					}
					break;
				case InstructionType.ReturnFromSubroutine:
					break loop;
			}
		}

		// we reached end of instructions
		if (instructionsBuilder.Count == 0)
		{
			return;
		}

		throw new ProfilerException("Method should end up with RTS");
	}

	internal static InstructionType GetInstructionType(ReadOnlySpan<byte> data) => data[0] switch
	{
		0x60 => InstructionType.ReturnFromSubroutine,
		0x20 => InstructionType.JumpToSubroutine,
		_ => InstructionType.Normal
	};
}