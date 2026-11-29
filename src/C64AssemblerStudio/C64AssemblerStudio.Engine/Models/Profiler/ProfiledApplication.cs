using System.Collections.Frozen;

namespace C64AssemblerStudio.Engine.Models.Profiler;

public record ProfiledApplication(
	ProfiledMethod? Entry,
	FrozenDictionary<ushort, ProfiledMethod> InterruptMethods);

public record ProfiledMethod(
	ushort EntryAddress,
	FrozenDictionary<ushort, ProfiledInstruction> Instructions);

public closed record ProfiledInstruction(ushort InstructionAddress, int Calls, long TotalTime);
public record ProfiledNormalInstruction(ushort InstructionAddress, int Calls, long TotalTime)
	: ProfiledInstruction(InstructionAddress, Calls, TotalTime);
public record ProfiledMethodCall(ushort InstructionAddress, int Calls, long TotalTime, ProfiledMethod Method)
	: ProfiledInstruction(InstructionAddress, Calls, TotalTime);