using Phan.PhanCore.Net;

namespace Phan.PhanLocalization.Net
{
    public struct PhanLanguageChanged : IPhanEvent
    {
        public string Language;
        public string PreviousLanguage;
    }
}
