using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using MyStore.Models;
using MyStore.Areas.Admin.Filters;

namespace MyStore.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class ProductsController : Controller
    {
        private MyStoreEntities db = new MyStoreEntities();

        // Helper method: Tìm Product theo ID (dùng chung cho Details, Edit, Delete)
        private Product FindProduct(int? id)
        {
            if (id == null)
            {
                return null;
            }
            return db.Product.Find(id);
        }

        // Helper method: Load danh sách Category cho DropDownList (dùng chung cho Create, Edit)
        private void LoadCategoryList(int? selectedCategoryID = null)
        {
            if (selectedCategoryID.HasValue)
            {
                ViewBag.CategoryID = new SelectList(db.Category, "CategoryID", "CategoryName", selectedCategoryID.Value);
            }
            else
            {
                ViewBag.CategoryID = new SelectList(db.Category, "CategoryID", "CategoryName");
            }
        }

        // GET: Admin/Products
        public ActionResult Index(string searchName, string sortBy, string sortOrder, int? page)
        {
            // Initialize ViewModel
            ProductSearchViewModel viewModel = new ProductSearchViewModel
            {
                SearchName = searchName,
                SortBy = string.IsNullOrEmpty(sortBy) ? "ProductName" : sortBy,
                SortOrder = string.IsNullOrEmpty(sortOrder) ? "ASC" : sortOrder,
                Page = page ?? 1,
                PageSize = 10
            };

            // Start with all products including Category
            var query = db.Product.Include(p => p.Category).AsQueryable();

            // Apply search filter - automatically search in Category Name, Product Name, and Product Description
            if (!string.IsNullOrEmpty(viewModel.SearchName))
            {
                string searchTerm = viewModel.SearchName.Trim();
                query = query.Where(p => p.Category.CategoryName.Contains(searchTerm) || 
                                         p.ProductName.Contains(searchTerm) ||
                                         (p.ProductDescription != null && p.ProductDescription.Contains(searchTerm)));
            }

            // Apply sorting
            switch (viewModel.SortBy)
            {
                case "ProductName":
                    query = viewModel.SortOrder == "ASC" 
                        ? query.OrderBy(p => p.ProductName) 
                        : query.OrderByDescending(p => p.ProductName);
                    break;
                case "CategoryName":
                    query = viewModel.SortOrder == "ASC"
                        ? query.OrderBy(p => p.Category.CategoryName)
                        : query.OrderByDescending(p => p.Category.CategoryName);
                    break;
                case "ProductPrice":
                    query = viewModel.SortOrder == "ASC"
                        ? query.OrderBy(p => p.ProductPrice)
                        : query.OrderByDescending(p => p.ProductPrice);
                    break;
                default:
                    query = query.OrderBy(p => p.ProductName);
                    break;
            }

            // Get total count
            viewModel.TotalCount = query.Count();

            // Calculate total pages
            viewModel.TotalPages = (int)Math.Ceiling((double)viewModel.TotalCount / viewModel.PageSize);

            // Apply pagination
            viewModel.Products = query
                .Skip((viewModel.Page - 1) * viewModel.PageSize)
                .Take(viewModel.PageSize)
                .ToList();

            // Load dropdown lists
            var sortOptions = new List<SelectListItem>
            {
                new SelectListItem { Text = "Product Name", Value = "ProductName" },
                new SelectListItem { Text = "Category", Value = "CategoryName" },
                new SelectListItem { Text = "Price", Value = "ProductPrice" }
            };
            viewModel.SortOptions = new SelectList(sortOptions, "Value", "Text", viewModel.SortBy);

            return View(viewModel);
        }

        // GET: Admin/Products/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            // Load product with Category included
            Product product = db.Product.Include(p => p.Category).FirstOrDefault(p => p.ProductID == id);
            if (product == null)
            {
                return HttpNotFound();
            }
            return View(product);
        }

        // GET: Admin/Products/Create
        public ActionResult Create()
        {
            LoadCategoryList();
            return View();
        }

        // POST: Admin/Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Product product, HttpPostedFileBase imageFile)
        {
            // Check if file is received (also check Request.Files in case model binding fails)
            if (imageFile == null && Request.Files.Count > 0)
            {
                imageFile = Request.Files["imageFile"] as HttpPostedFileBase;
            }
            
            // Handle file upload if provided
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                try
                {
                    // Validate file type
                    string extension = System.IO.Path.GetExtension(imageFile.FileName).ToLower();
                    string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
                    if (!allowedExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("imageFile", "Invalid file type. Only image files (JPG, PNG, GIF, BMP, WEBP) are allowed.");
                        LoadCategoryList(product.CategoryID);
                        return View(product);
                    }

                    // Validate file size (max 10MB)
                    if (imageFile.ContentLength > 10 * 1024 * 1024)
                    {
                        ModelState.AddModelError("imageFile", "File size too large. Maximum size is 10MB.");
                        LoadCategoryList(product.CategoryID);
                        return View(product);
                    }

                    string fileName = Guid.NewGuid().ToString() + extension;
                    string uploadPath = Server.MapPath("~/Content/Images/Products/");
                    
                    // Ensure uploadPath is not null or empty
                    if (string.IsNullOrEmpty(uploadPath))
                    {
                        throw new Exception("Cannot determine upload path. Server.MapPath returned null or empty.");
                    }
                    
                    // Create directory if it doesn't exist
                    if (!System.IO.Directory.Exists(uploadPath))
                    {
                        System.IO.Directory.CreateDirectory(uploadPath);
                    }
                    
                    // Verify directory was created
                    if (!System.IO.Directory.Exists(uploadPath))
                    {
                        throw new Exception("Failed to create upload directory: " + uploadPath);
                    }
                    
                    string filePath = System.IO.Path.Combine(uploadPath, fileName);
                    
                    // Save the file
                    imageFile.SaveAs(filePath);
                    
                    // Verify file was saved
                    if (!System.IO.File.Exists(filePath))
                    {
                        throw new Exception("File was not saved successfully. Path: " + filePath);
                    }
                    
                    // Set the image path from uploaded file
                    product.ProductImage = "~/Content/Images/Products/" + fileName;
                }
                catch (Exception ex)
                {
                    // Log the full exception for debugging
                    string errorMessage = "Error uploading image: " + ex.Message;
                    if (ex.InnerException != null)
                    {
                        errorMessage += " Inner Exception: " + ex.InnerException.Message;
                    }
                    
                    ModelState.AddModelError("imageFile", errorMessage);
                    LoadCategoryList(product.CategoryID);
                    return View(product);
                }
            }
            else
            {
                // No file uploaded - set to default image
                product.ProductImage = "~/Content/Images/Products/default.png";
            }

            // Validate model state and save
            if (ModelState.IsValid)
            {
                try
                {
                    db.Product.Add(product);
                    db.SaveChanges();
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error saving product: " + ex.Message);
                    LoadCategoryList(product.CategoryID);
                    return View(product);
                }
            }

            // If model state is invalid, reload categories and return view
            LoadCategoryList(product.CategoryID);
            return View(product);
        }

        // GET: Admin/Products/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Product product = FindProduct(id);
            if (product == null)
            {
                return HttpNotFound();
            }
            LoadCategoryList(product.CategoryID);
            return View(product);
        }

        // POST: Admin/Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "ProductID,CategoryID,ProductName,ProductPrice,ProductImage,ProductDescription")] Product product, HttpPostedFileBase imageFile)
        {
            // Check if file is received (also check Request.Files in case model binding fails)
            if (imageFile == null && Request.Files.Count > 0)
            {
                imageFile = Request.Files["imageFile"] as HttpPostedFileBase;
            }
            
            // Get existing product to preserve old image if no new file is uploaded
            Product existingProduct = db.Product.Find(product.ProductID);
            if (existingProduct == null)
            {
                return HttpNotFound();
            }
            
            // Handle file upload if provided
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                try
                {
                    // Validate file type
                    string extension = System.IO.Path.GetExtension(imageFile.FileName).ToLower();
                    string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
                    if (!allowedExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("imageFile", "Invalid file type. Only image files (JPG, PNG, GIF, BMP, WEBP) are allowed.");
                        LoadCategoryList(product.CategoryID);
                        product.ProductImage = existingProduct.ProductImage; // Keep old image
                        return View(product);
                    }

                    // Validate file size (max 10MB)
                    if (imageFile.ContentLength > 10 * 1024 * 1024)
                    {
                        ModelState.AddModelError("imageFile", "File size too large. Maximum size is 10MB.");
                        LoadCategoryList(product.CategoryID);
                        product.ProductImage = existingProduct.ProductImage; // Keep old image
                        return View(product);
                    }
                    
                    // Delete old image if exists and is in the upload folder
                    if (!string.IsNullOrEmpty(existingProduct.ProductImage) && existingProduct.ProductImage.StartsWith("~/Content/Images/Products/"))
                    {
                        string oldFilePath = Server.MapPath(existingProduct.ProductImage);
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            try
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                            catch
                            {
                                // Ignore deletion errors
                            }
                        }
                    }
                    
                    // Save new image
                    string fileName = Guid.NewGuid().ToString() + extension;
                    string uploadPath = Server.MapPath("~/Content/Images/Products/");
                    
                    // Ensure uploadPath is not null or empty
                    if (string.IsNullOrEmpty(uploadPath))
                    {
                        throw new Exception("Cannot determine upload path. Server.MapPath returned null or empty.");
                    }
                    
                    // Create directory if it doesn't exist
                    if (!System.IO.Directory.Exists(uploadPath))
                    {
                        System.IO.Directory.CreateDirectory(uploadPath);
                    }
                    
                    // Verify directory was created
                    if (!System.IO.Directory.Exists(uploadPath))
                    {
                        throw new Exception("Failed to create upload directory: " + uploadPath);
                    }
                    
                    string filePath = System.IO.Path.Combine(uploadPath, fileName);
                    imageFile.SaveAs(filePath);
                    
                    // Verify file was saved
                    if (!System.IO.File.Exists(filePath))
                    {
                        throw new Exception("File was not saved successfully. Path: " + filePath);
                    }
                    
                    // Set the image path from uploaded file
                    product.ProductImage = "~/Content/Images/Products/" + fileName;
                }
                catch (Exception ex)
                {
                    string errorMessage = "Error uploading image: " + ex.Message;
                    if (ex.InnerException != null)
                    {
                        errorMessage += " Inner Exception: " + ex.InnerException.Message;
                    }
                    
                    ModelState.AddModelError("imageFile", errorMessage);
                    LoadCategoryList(product.CategoryID);
                    product.ProductImage = existingProduct.ProductImage; // Keep old image
                    return View(product);
                }
            }
            else
            {
                // If no file uploaded, keep the old image or use default if null
                if (string.IsNullOrEmpty(existingProduct.ProductImage))
                {
                    product.ProductImage = "~/Content/Images/Products/default.png";
                }
                else
                {
                    product.ProductImage = existingProduct.ProductImage;
                }
            }
            
            // Validate model state and save
            if (ModelState.IsValid)
            {
                try
                {
                    // Update existing product properties instead of attaching a new entity
                    existingProduct.CategoryID = product.CategoryID;
                    existingProduct.ProductName = product.ProductName;
                    existingProduct.ProductPrice = product.ProductPrice;
                    existingProduct.ProductImage = product.ProductImage;
                    existingProduct.ProductDescription = product.ProductDescription;
                    
                    db.SaveChanges();
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error saving product: " + ex.Message);
                    LoadCategoryList(product.CategoryID);
                    return View(product);
                }
            }
            
            LoadCategoryList(product.CategoryID);
            return View(product);
        }

        // GET: Admin/Products/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Product product = FindProduct(id);
            if (product == null)
            {
                return HttpNotFound();
            }
            return View(product);
        }

        // POST: Admin/Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Product product = db.Product.Find(id);
            db.Product.Remove(product);
            db.SaveChanges();
            return RedirectToAction("Index");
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
