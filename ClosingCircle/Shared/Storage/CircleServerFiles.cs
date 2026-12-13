using Holdfast.Modding;

namespace ClosingCircle.Shared.Storage
{
    // The mod's server part: a second IHoldfastMod that the server loads beside ClosingCircleHoldfastMod, only to hand over file access.
    [ServerOnly]
    public sealed class CircleServerFiles : IHoldfastMod
    {
        public void OnModLoaded(ModHandles handles, ModLoadReason reason) => ServerFilesSeam.Current = new ServerFiles();

        public void OnModUnloaded(ModUnloadReason reason) => ServerFilesSeam.Current = null;
    }
}
