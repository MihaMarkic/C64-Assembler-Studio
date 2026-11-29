using System.Collections.Frozen;

namespace C64AssemblerStudio.Engine.Models.Profiler;

public class ProfiledMethodBuilder
{
	public ushort? EntryAddress { get; set; }
	public Dictionary<ushort, ProfiledInstructionBuilder> Instructions { get; } = new();

	public ProfiledMethod? ToMethod()
	{
		if (EntryAddress is null)
		{
			return null;
		}
		
		return new ProfiledMethod(
			EntryAddress.Value, 
			Instructions
				.ToFrozenDictionary(
					b => b.Key, 
					b => b.Value.ToInstruction())
		);
	}
}

public closed class ProfiledInstructionBuilder
{
	public ushort InstructionAddress { get; }
	public int Calls { get; set; }
	public long TotalTime { get; set; }

	protected ProfiledInstructionBuilder(ushort instructionAddress, int calls, long totalTime)
	{
		InstructionAddress = instructionAddress;
		Calls = calls;
		TotalTime = totalTime;
	}

	public abstract ProfiledInstruction ToInstruction();
}

public class ProfiledNormalInstructionBuilder: ProfiledInstructionBuilder
{
	public ProfiledNormalInstructionBuilder(ushort instructionAddress, int calls, long totalTime)
		: base(instructionAddress, calls, totalTime)
	{ }

	public override ProfiledInstruction ToInstruction()
	{
		return new ProfiledNormalInstruction(InstructionAddress, Calls, TotalTime);
	}
}
public class ProfiledMethodCallBuilder: ProfiledInstructionBuilder
{
	public ProfiledMethodBuilder ProfiledMethodBuilder { get; } = new();

	public ProfiledMethodCallBuilder(ushort instructionAddress, int calls, long totalTime)
		: base(instructionAddress, calls, totalTime)
	{ }

	public override ProfiledInstruction ToInstruction()
	{
		return new ProfiledMethodCall(InstructionAddress, Calls, TotalTime, ProfiledMethodBuilder.ToMethod());
	}
}