using Phan.PhanLocalization.Net;

namespace Phan.PhanEntities.Net
{
    public abstract class PhanTemplate : PhanData
    {
        public PhanTemplate() : base() { }

        public override bool TryGetText(string name, out string text, object context = null)
        {
            if (base.TryGetText(name, out text, context)) return true;

            return PhanLocalizationHub.TryGet($"{this.Database?.LocKey}{FIRST_ID}.{name}", out text, (context ?? this));
        }
    }
}
