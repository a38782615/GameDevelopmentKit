using MongoDB.Bson.Serialization.Attributes;

namespace ET.Client
{
    [ComponentOf(typeof(UIComponent))]
    public class UIFormLoginComponent : UGFUIForm<MonoUIFormLogin>, IAwake,
        IUGFUIFormOnOpen, IUGFUIFormOnClose, IUGFUIFormOnUpdate
    {
        [BsonIgnore] public float Elapsed;
        [BsonIgnore] public bool Entering;
    }
}
