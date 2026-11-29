using Righthand.ViceMonitor.Bridge.Shared;

namespace C64AssemblerStudio.Engine.Models.Profiler;

/// <summary>
/// Holds <see cref="CpuHistoryItem"/> plus cycles count the instruction consumed.
/// </summary>
/// <param name="Item"></param>
/// <param name="Cycles"></param>
public record ExtendedCpuHistoryItem(CpuHistoryItem Item, byte Cycles);