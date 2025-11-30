using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using MyStore.Models;

namespace MyStore.Controllers
{
    [Authorize] // Require login to access
    public class CustomersController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        // GET: Customers/Details
        public ActionResult Details()
        {
            string username = Session["Username"] as string;
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login", "Account");
            }

            Customer customer = db.Customer.Include(c => c.User).FirstOrDefault(c => c.Username == username);
            if (customer == null)
            {
                return HttpNotFound();
            }
            return View(customer);
        }

        // GET: Customers/Edit
        public ActionResult Edit()
        {
            string username = Session["Username"] as string;
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login", "Account");
            }

            Customer customer = db.Customer.FirstOrDefault(c => c.Username == username);
            if (customer == null)
            {
                return HttpNotFound();
            }
            return View(customer);
        }

        // POST: Customers/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "CustomerID,Username,CustomerName,CustomerPhone,CustomerEmail,CustomerAddress")] Customer customer)
        {
            string username = Session["Username"] as string;
            if (string.IsNullOrEmpty(username) || customer.Username != username)
            {
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                Customer existingCustomer = db.Customer.Find(customer.CustomerID);
                if (existingCustomer == null || existingCustomer.Username != username)
                {
                    return HttpNotFound();
                }

                // Update customer information
                existingCustomer.CustomerName = customer.CustomerName;
                existingCustomer.CustomerPhone = customer.CustomerPhone;
                existingCustomer.CustomerEmail = customer.CustomerEmail;
                existingCustomer.CustomerAddress = customer.CustomerAddress;

                try
                {
                    db.SaveChanges();
                    return RedirectToAction("Details");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error updating profile: " + ex.Message);
                    return View(customer);
                }
            }
            return View(customer);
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
}

