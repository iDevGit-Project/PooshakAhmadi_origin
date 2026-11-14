using Microsoft.AspNetCore.Mvc;

namespace Gbook.Web.ViewComponents
{
    #region کامپوننت هدر قالب فروشگاه
    public class HeaderShopDetailsViewComponent : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View("HeaderShopDetails");
        }
    }
    #endregion
}
