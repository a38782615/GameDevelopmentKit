using System.Threading;

namespace ET.Client
{
    [ComponentOf(typeof(Scene))]
    public partial class TidalMapComponent : Entity, IAwake<int>, IUpdate, IDestroy
    {
        public const int DefaultSeed = 731952;
        public const string StudioRequest = "ET.GenAtom.TidalIsles.Studio";
        public const string PlayRequest = "ET.GenAtom.TidalIsles.Play";
        public TidalMapView View;
        public CancellationTokenSource Lifetime;
    }
}
