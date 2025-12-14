using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWeb.DataAccess.Repository.IRepository;
using MyWeb.Models;
using MyWeb.Models.DTO;
using MyWeb.Utility;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace MyWeb.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IUnitOfWork _unitOfWork;
        string baseURL = "http://localhost:5555/";
		public HomeController(ILogger<HomeController> logger, IUnitOfWork unitOfWork)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
        }

        public IActionResult Index()
        {
            
            IEnumerable<Product> productList = _unitOfWork.Product.GetAll(includeProperties: "Category");
            return View(productList);
        }

		public async Task<ActionResult> Details(int productId)
		{
            List<string> sanphamgoiy = new List<string>();
            using(var client = new HttpClient())
			{
				client.BaseAddress = new Uri(baseURL);
				client.DefaultRequestHeaders.Accept.Clear();
				client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
				HttpResponseMessage getData = await client.GetAsync($"api?Id={productId}");
				if (getData.IsSuccessStatusCode)
				{
					string results = await getData.Content.ReadAsStringAsync();
                    var productResponse = JsonConvert.DeserializeObject<ProductResponse>(results);

					sanphamgoiy = productResponse.SanPhamGoiY;

                    ViewBag.HienThiSanPhamGoiY = sanphamgoiy;

                }
			}
            ViewBag.productList = _unitOfWork.Product.GetAll(includeProperties: "Category");
            //return View(productList);

            ShoppingCart cart = new()
            {
                Product = _unitOfWork.Product.Get(u => u.Id == productId, includeProperties: "Category"),
                Count = 1,
                ProductId = productId //Populate the ProductId property of the ShoppingCart object
            };
            return View(cart);
        } //This method is used to display the details of a product

        [HttpPost]
        [Authorize]
        public IActionResult Details(ShoppingCart shoppingCart)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity; 
            var userId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier).Value; //Get the userId of the logged in user
            shoppingCart.ApplicationUserId = userId; //Populate the ApplicationUserId property of the ShoppingCart object

            ShoppingCart cartFromDb = _unitOfWork.ShoppingCart.Get(u => u.ApplicationUserId == userId 
                && u.ProductId == shoppingCart.ProductId); //Check if the product is already in the shopping cart
            if (cartFromDb != null)
            {
                //shopping cart exists
                cartFromDb.Count += shoppingCart.Count;
                _unitOfWork.ShoppingCart.Update(cartFromDb);
                _unitOfWork.Save();
            }
            else
            {
                //no shopping cart exists
                _unitOfWork.ShoppingCart.Add(shoppingCart);
                _unitOfWork.Save();

                HttpContext.Session.SetInt32(SD.SessionCart, _unitOfWork.ShoppingCart
                    .GetAll(u => u.ApplicationUserId == userId).Count());
			}
            TempData["success"] = "Cart updated successfully";
            

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
