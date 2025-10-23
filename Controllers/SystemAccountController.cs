using Microsoft.AspNetCore.Mvc;
using NguyenVanBien_SE18C.NET_A01.Models;
using NguyenVanBien_SE18C.NET_A01.Services;
using NguyenVanBien_SE18C.NET_A01.Helpers;

namespace NguyenVanBien_SE18C.NET_A01.Controllers
{
    public class SystemAccountController : Controller
    {
        private readonly ISystemAccountService _accountService;

        public SystemAccountController(ISystemAccountService accountService)
        {
            _accountService = accountService;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return role == "0";
        }

        private bool IsStaff()
        {
            return SessionHelper.IsStaff(HttpContext.Session);
        }

        public IActionResult Index(string searchTerm)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var accounts = _accountService.GetAllAccounts();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                accounts = accounts.Where(a =>
                    (a.AccountName != null && a.AccountName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)) ||
                    (a.AccountEmail != null && a.AccountEmail.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            ViewBag.SearchTerm = searchTerm;
            return View(accounts);
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            return PartialView("_CreateEditModal", new SystemAccount());
        }

        [HttpPost]
        public IActionResult Create(SystemAccount account)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (ModelState.IsValid)
            {
                _accountService.AddAccount(account);
                return Json(new { success = true });
            }

            return PartialView("_CreateEditModal", account);
        }

        [HttpGet]
        public IActionResult Edit(short id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var account = _accountService.GetAccountById(id);
            if (account == null)
            {
                return NotFound();
            }

            return PartialView("_CreateEditModal", account);
        }

        [HttpPost]
        public IActionResult Edit(SystemAccount account)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (ModelState.IsValid)
            {
                _accountService.UpdateAccount(account);
                return Json(new { success = true });
            }

            return PartialView("_CreateEditModal", account);
        }

        [HttpPost]
        public IActionResult Delete(short id)
        {
            if (!IsAdmin())
            {
                return Json(new { success = false, message = "Access denied" });
            }

            try
            {
                _accountService.DeleteAccount(id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Profile Management for Staff
        [HttpGet]
        public IActionResult Profile()
        {
            if (!IsStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var userId = SessionHelper.GetCurrentUserId(HttpContext.Session);
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var account = _accountService.GetAccountById(userId.Value);
            if (account == null)
            {
                return NotFound();
            }

            return View(account);
        }

        [HttpGet]
        public IActionResult EditProfile()
        {
            if (!IsStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var userId = SessionHelper.GetCurrentUserId(HttpContext.Session);
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var account = _accountService.GetAccountById(userId.Value);
            if (account == null)
            {
                return NotFound();
            }

            return PartialView("_ProfileModal", account);
        }

        [HttpPost]
        public IActionResult EditProfile(SystemAccount account)
        {
            if (!IsStaff())
            {
                return Json(new { success = false, message = "Access denied" });
            }

            var userId = SessionHelper.GetCurrentUserId(HttpContext.Session);
            if (!userId.HasValue)
            {
                return Json(new { success = false, message = "User not logged in" });
            }

            // Ensure the user can only edit their own profile
            if (account.AccountID != userId.Value)
            {
                return Json(new { success = false, message = "You can only edit your own profile" });
            }

            // Remove validation for AccountRole, AccountID, and AccountPassword
            ModelState.Remove("AccountRole");
            ModelState.Remove("AccountID");
            ModelState.Remove("AccountPassword");

            if (ModelState.IsValid)
            {
                var existingAccount = _accountService.GetAccountById(userId.Value);
                if (existingAccount == null)
                {
                    return Json(new { success = false, message = "Account not found" });
                }

                // Update only allowed fields
                existingAccount.AccountName = account.AccountName;
                existingAccount.AccountEmail = account.AccountEmail;
                
                // Only update password if a new one is provided
                if (!string.IsNullOrWhiteSpace(account.AccountPassword))
                {
                    existingAccount.AccountPassword = account.AccountPassword;
                }

                _accountService.UpdateAccount(existingAccount);

                // Update session with new name and email
                HttpContext.Session.SetString("UserName", account.AccountName ?? "");
                HttpContext.Session.SetString("UserEmail", account.AccountEmail ?? "");

                return Json(new { success = true });
            }

            return PartialView("_ProfileModal", account);
        }
    }
}
