using C64AssemblerStudio.Engine.Models.Profiler;
using Righthand.ViceMonitor.Bridge.Shared;

namespace C64AssemblerStudio.Engine.Extensions;

public static class CpuHistoryItemAsyncEnumerable
{
	extension(IAsyncEnumerable<CpuHistoryItem> source)
	{
		public async IAsyncEnumerable<ExtendedCpuHistoryItem> Extends()
		{
			var enumerator = source.GetAsyncEnumerator();
			if (await enumerator.MoveNextAsync())
			{
				var current = enumerator.Current;
				while (await enumerator.MoveNextAsync())
				{
					var item = enumerator.Current;
					yield return new ExtendedCpuHistoryItem(current, (byte)(item.CpuClock - current.CpuClock));
					current = item;
				}
				yield return new ExtendedCpuHistoryItem(current, 6); // last one should be RTS with 6 cycles
			}
		}
	}
}
