namespace Dalamud.Plugin.Ipc;

public class TestIpc
{
    internal TargetRangeRing.PositionHints Hints = new();
    internal long Now;
    internal bool Reject;
    public ICallGateSubscriber<A,B,C,R> GetIpcSubscriber<A,B,C,R>(string name) =>
        new((a,b,c) => (R)(object)(!Reject && Hints.Set((string)(object)a!, (ulong)(object)b!,
            name == "TargetRangeRing.V1.Rear", (int)(object)c!, Now)));
    public ICallGateSubscriber<A,R> GetIpcSubscriber<A,R>(string name) =>
        new(a => (R)(object)Hints.Clean((string)(object)a!));
}
public class ICallGateSubscriber<A,B,C,R>(Func<A,B,C,R> call)
{
    public R InvokeFunc(A a,B b,C c) => call(a,b,c);
}
public class ICallGateSubscriber<A,R>(Func<A,R> call)
{
    public R InvokeFunc(A a) => call(a);
}
