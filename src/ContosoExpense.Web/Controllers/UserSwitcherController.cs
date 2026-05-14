using System.Linq;
using ContosoExpense.Web.Data;
using ContosoExpense.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContosoExpense.Web.Controllers
{
    public class UserSwitcherController : Controller
    {
        private readonly ContosoDbContext _db;
        private readonly ICurrentUserService _user;

        public UserSwitcherController(ContosoDbContext db, ICurrentUserService user)
        {
            _db = db;
            _user = user;
        }

        // POST: /UserSwitcher/Switch
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Switch(int userId, string returnUrl)
        {
            if (_db.Users.Any(u => u.Id == userId))
            {
                _user.SetCurrentUser(userId);
            }
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }
    }
}
