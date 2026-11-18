using DomCoreERP.API.Binders;

using Microsoft.AspNetCore.Mvc;

public class PaginationArg
{
    const int MaxPageSize = 100;
    
    private int _pageSize = 20;
    private int _pageIndex = 1;
    [ModelBinder(BinderType = typeof(EmptyStringIntModelBinder))]
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = Math.Min(MaxPageSize, Math.Max(1, value));
    }
    [ModelBinder(BinderType = typeof(EmptyStringIntModelBinder))]

    public int PageIndex
    {
        get => _pageIndex;
        set => _pageIndex = Math.Max(1, value);
    }
}