using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using MyStore.Models;

namespace MyStore.Controllers
{
    public class AccountController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        // GET: Account/Register
        public ActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register([Bind(Include = "Username,Password,ConfirmPassword,CustomerName,CustomerPhone,CustomerEmail,CustomerAddress")] RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if username already exists
                if (db.User.Any(u => u.Username == model.Username))
                {
                    ModelState.AddModelError("Username", "Username already exists. Please choose a different username.");
                    return View(model);
                }

                try
                {
                    // Create User account
                    User newUser = new User
                    {
                        Username = model.Username,
                        Password = model.Password, // In production, hash the password
                        UserRole = "U" // U = User (Customer), A = Admin
                    };
                    db.User.Add(newUser);

                    // Create Customer profile
                    Customer newCustomer = new Customer
                    {
                        Username = model.Username,
                        CustomerName = model.CustomerName,
                        CustomerPhone = model.CustomerPhone,
                        CustomerEmail = model.CustomerEmail,
                        CustomerAddress = model.CustomerAddress
                    };
                    db.Customer.Add(newCustomer);

                    db.SaveChanges();

                    // Auto login after registration
                    FormsAuthentication.SetAuthCookie(model.Username, false);
                    Session["Username"] = model.Username;
                    Session["UserRole"] = "U";

                    return RedirectToAction("Details", "Customers");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error registering account: " + ex.Message);
                    return View(model);
                }
            }

            return View(model);
        }

        // GET: Account/Login
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            if (ModelState.IsValid)
            {
                // Check if user exists and password matches
                User user = db.User.FirstOrDefault(u => u.Username == model.Username && u.Password == model.Password);
                
                if (user != null)
                {
                    // Set authentication cookie
                    FormsAuthentication.SetAuthCookie(user.Username, model.RememberMe);
                    Session["Username"] = user.Username;
                    Session["UserRole"] = user.UserRole;

                    // Redirect based on role
                    if (user.UserRole == "A")
                    {
                        return RedirectToLocal(returnUrl ?? Url.Action("Index", "Home", new { area = "Admin" }));
                    }
                    else
                    {
                        return RedirectToLocal(returnUrl ?? Url.Action("Details", "Customers"));
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Invalid username or password.");
                }
            }

            return View(model);
        }

        // GET: Account/ChangePassword
        [Authorize]
        public ActionResult ChangePassword()
        {
            return View();
        }

        // POST: Account/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                string username = User.Identity.Name;
                if (string.IsNullOrEmpty(username))
                {
                    return RedirectToAction("Login", "Account");
                }

                // Get current user
                User user = db.User.FirstOrDefault(u => u.Username == username);
                if (user == null)
                {
                    ModelState.AddModelError("", "User not found.");
                    return View(model);
                }

                // Verify current password
                string currentPassword = (model.CurrentPassword ?? "").Trim();
                string storedPassword = (user.Password ?? "").Trim();

                if (string.IsNullOrEmpty(currentPassword) || storedPassword != currentPassword)
                {
                    ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
                    return View(model);
                }

                // Update password
                try
                {
                    user.Password = model.NewPassword; // In production, hash the password
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Password changed successfully!";
                    return RedirectToAction("ChangePassword");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error changing password: " + ex.Message);
                    return View(model);
                }
            }

            return View(model);
        }

        // GET: Account/Logout
        [Authorize]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            return RedirectToAction("Login", "Account");
        }

        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // ViewModel for Register
    public class RegisterViewModel
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Username is required")]
        [System.ComponentModel.DataAnnotations.StringLength(255, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 255 characters")]
        public string Username { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Password is required")]
        [System.ComponentModel.DataAnnotations.StringLength(50, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 50 characters")]
        [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
        public string Password { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Please confirm your password")]
        [System.ComponentModel.DataAnnotations.Compare("Password", ErrorMessage = "Password and confirmation password do not match")]
        [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
        public string ConfirmPassword { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Customer name is required")]
        public string CustomerName { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Phone number is required")]
        [System.ComponentModel.DataAnnotations.StringLength(15, ErrorMessage = "Phone number must not exceed 15 characters")]
        public string CustomerPhone { get; set; }

        [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Invalid email address")]
        public string CustomerEmail { get; set; }

        public string CustomerAddress { get; set; }
    }

    // ViewModel for Login
    public class LoginViewModel
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Username is required")]
        public string Username { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Password is required")]
        [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
        public string Password { get; set; }

        public bool RememberMe { get; set; }
    }
}

