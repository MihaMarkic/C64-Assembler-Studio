using System.Runtime.CompilerServices;
using AutoFixture;
using C64AssemblerStudio.Engine.Exceptions;
using C64AssemblerStudio.Engine.Extensions;
using C64AssemblerStudio.Engine.Models;
using C64AssemblerStudio.Engine.ViewModels;
using C64AssemblerStudio.Engine.ViewModels.Tools;
using NUnit.Framework;
using Righthand.ViceMonitor.Bridge.Commands;
using Righthand.ViceMonitor.Bridge.Responses;
using Righthand.ViceMonitor.Bridge.Shared;
using TestsBase;
using static Righthand.RetroDbgDataProvider.CpuInstructions;

namespace C64AssemblerStudio.Engine.Test.ViewModels;

[TestFixture]
public class ProfilerViewModelTest: BaseTest<ProfilerViewModel>
{
	public class MockSource
	{
		private readonly ImmutableArray<CpuHistoryItem> _data;
		
		public MockSource(ImmutableArray<CpuHistoryItem> data)
		{
			_data = data;
		}

		// ReSharper disable once AsyncMethodWithoutAwait
		public async IAsyncEnumerable<CpuHistoryItem> GetDataAsync([EnumeratorCancellation] CancellationToken ct = default)
		{
			foreach (var d in _data)
			{
				yield return d;
			}
		}
	}
	
	public class CreateMethodAsyncTest : ProfilerViewModelTest
	{
		[Test]
		public void GivenNoSourceInstructions_ReturnsEmptyApplication()
		{
			var source = new MockSource([]);
			
			
		}
	}

	public class CreateApplicationAsyncTest : ProfilerViewModelTest
	{
		[SetUp]
		public new void SetUp()
		{
			var registers = Fixture.Freeze<RegistersViewModel>();
			var registersResponse = new RegistersAvailableResponse(1, ErrorCode.OK, [new FullRegisterItem(3, 2, "PC")]);
			registers.Init(registersResponse);
		}
		[Test]
		public async Task GivenNoSourceInstructions_ReturnsEmptyApplication()
		{
			var source = new MockSource([])
				.GetDataAsync().Extends().GetAsyncEnumerator();
			
			var actual = await Target.CreateApplicationAsync(source, CancellationToken.None);
			
			Assert.That(actual.Entry, Is.Null);
			Assert.That(actual.InterruptMethods, Is.Empty);
		}

		[Test]
		public async Task GivenSingleInstructionWithoutReturn_ThrowsAnError()
		{
			var source = new MockSource([
					new CpuHistoryItem([new((byte)Register6510.PC, 0x2000)], 0, [Nop, 0, 0, 0])
				])
				.GetDataAsync().Extends().GetAsyncEnumerator();

			await Assert.ThrowsAsync<ProfilerException>(() => Target.CreateApplicationAsync(source, CancellationToken.None));
		}
		[Test]
		public async Task GivenSingleInstructionAndReturn_ReturnsApplicationWithSingleMethod()
		{
			var source = new MockSource([
					new CpuHistoryItem([new((byte)Register6510.PC, 0x2000)], 0, [Nop, 0, 0, 0]),
					new CpuHistoryItem([new((byte)Register6510.PC, 0x2000)], 0, [Nop, 0, 0, 0])
				])
				.GetDataAsync().Extends().GetAsyncEnumerator();

			await Assert.ThrowsAsync<ProfilerException>(() => Target.CreateApplicationAsync(source, CancellationToken.None));
		}
	}
}