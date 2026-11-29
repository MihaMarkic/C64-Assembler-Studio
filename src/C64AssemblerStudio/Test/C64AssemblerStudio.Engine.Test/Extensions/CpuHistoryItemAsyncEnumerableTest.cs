using System.Runtime.CompilerServices;
using C64AssemblerStudio.Engine.Extensions;
using NUnit.Framework;
using Righthand.ViceMonitor.Bridge.Shared;

namespace C64AssemblerStudio.Engine.Test.Extensions;

[TestFixture]
public class CpuHistoryItemAsyncEnumerableTest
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
	public class Extends : CpuHistoryItemAsyncEnumerableTest
	{
		[Test]
		public async Task WhenSourceIsEmpty_DoesNotThrow()
		{
			var source = new MockSource([]);
			
			_ = await source.GetDataAsync().Extends().LastOrDefaultAsync();
		}
		
		[Test]
		public async Task WhenSourceHasSingleElement_ReturnsItWithSixCycles()
		{
			var source = new MockSource([new CpuHistoryItem([], 21321321L, [])]);
			
			var actual = await source.GetDataAsync().Extends().LastAsync();
			
			Assert.That(actual.Cycles, Is.EqualTo(6));
		}
		
		[Test]
		public async Task WhenSourceHasTwoElements_ReturnsTwoElements()
		{
			var source = new MockSource([
				new ([], 0, []),
				new ([], 2, [])
			]);
			
			var actual = await source.GetDataAsync().Extends().CountAsync();
			
			Assert.That(actual, Is.EqualTo(2));
		}
		
		[Test]
		public async Task WhenSourceHasTwoElements_ReturnsCorrectCycles()
		{
			var source = new MockSource([
				new ([], 0, []),
				new ([], 2, [])
			]);

			var actual = (await source.GetDataAsync().Extends().ToListAsync())
				.Select(i => i.Cycles);
			
			Assert.That(actual, Is.EquivalentTo([2, 6]));
		}
	}
}