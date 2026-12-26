using Phan.PhanCore.Net;

namespace Phan.PhanEntities.Net
{
    public struct PhanEntityDeleted<T> : IPhanEvent where T : PhanData
    {
        public T Entity;
    }
}
