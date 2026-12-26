using Phan.PhanCore.Net;

namespace Phan.PhanEntities.Net
{
    public struct PhanEntityCreated<T> : IPhanEvent where T : PhanData
    {
        public T Entity;
    }
}
