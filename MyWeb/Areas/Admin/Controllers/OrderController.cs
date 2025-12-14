using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using MyWeb.DataAccess.Repository.IRepository;
using MyWeb.Models;
using MyWeb.Models.ViewModels;
using MyWeb.Utility;
using Stripe;
using Stripe.Checkout;
using System.Diagnostics;
using System.Security.Claims;

namespace MyWeb.Areas.Admin.Controllers
{
	[Area("Admin")]
	[Authorize]  
	public class OrderController : Controller
	{
		private readonly IUnitOfWork _unitOfWork;
		[BindProperty]
		public OrderVM OrderVM { get; set; }
        public OrderController(IUnitOfWork unitOfWork)
		{
			_unitOfWork = unitOfWork;
		}
		public IActionResult Index()
		{
			return View();
		}
		public IActionResult Details(int orderId)
		{
            OrderVM = new()
			{
				OrderHeader = _unitOfWork.OrderHeader.Get(u => u.Id == orderId, includeProperties: "ApplicationUser"), // get order header with user details
				OrderDetail = _unitOfWork.OrderDetail.GetAll(u => u.OrderHeaderId == orderId, includeProperties: "Product") // get all order details with product details
			};

			return View(OrderVM);
		}

		[HttpPost] // update order status
        [Authorize(Roles = SD.Role_Admin + "," + SD.Role_Employee)]
        public IActionResult UpdateOrderDetail()
        {
            var orderHeaderFromDb = _unitOfWork.OrderHeader.Get(u=>u.Id==OrderVM.OrderHeader.Id); // get order header from db
			orderHeaderFromDb.Name = OrderVM.OrderHeader.Name; // update order header name
			orderHeaderFromDb.PhoneNumber = OrderVM.OrderHeader.PhoneNumber; 
			orderHeaderFromDb.StreetAddress = OrderVM.OrderHeader.StreetAddress; 
			orderHeaderFromDb.City = OrderVM.OrderHeader.City; 
			orderHeaderFromDb.State = OrderVM.OrderHeader.State; 
			orderHeaderFromDb.PostalCode = OrderVM.OrderHeader.PostalCode; 
			if(!string.IsNullOrEmpty(OrderVM.OrderHeader.Carrier)) // if carrier is not null
			{
				orderHeaderFromDb.Carrier = OrderVM.OrderHeader.Carrier;
            } // update carrier
            if (!string.IsNullOrEmpty(OrderVM.OrderHeader.TrackingNumber)) // if tracking number is not null
			{
                orderHeaderFromDb.TrackingNumber = OrderVM.OrderHeader.TrackingNumber;
            } // update tracking number
            _unitOfWork.OrderHeader.Update(orderHeaderFromDb); // update order header
            _unitOfWork.Save(); 

			TempData["Success"] = "Order details updated successfully"; 
            return RedirectToAction(nameof(Details), new {orderId = orderHeaderFromDb.Id}); // redirect to details page with order id as parameter
        }

        // order is ready for processing
        [HttpPost]
        [Authorize(Roles = SD.Role_Admin + "," + SD.Role_Employee)]
		public IActionResult StartProcessing()
		{
			_unitOfWork.OrderHeader.UpdateStatus(OrderVM.OrderHeader.Id, SD.StatusInProcess);
			_unitOfWork.Save();

            TempData["Success"] = "Order details updated successfully";
            return RedirectToAction(nameof(Details), new { orderId = OrderVM.OrderHeader.Id }); // redirect to details page with order id as parameter
        }

        // order is ready for shipment
        [HttpPost]
        [Authorize(Roles = SD.Role_Admin + "," + SD.Role_Employee)]
        public IActionResult ShipOrder()
        {
			var orderHeader = _unitOfWork.OrderHeader.Get(u => u.Id == OrderVM.OrderHeader.Id); // get order header

			orderHeader.TrackingNumber = OrderVM.OrderHeader.TrackingNumber; // update tracking number
			orderHeader.Carrier = OrderVM.OrderHeader.Carrier; // update carrier
			orderHeader.OrderStatus = SD.StatusShipped; // update order status
            orderHeader.ShippingDate = DateTime.Now; // update shipping date
			if(orderHeader.PaymentStatus == SD.PaymentStatusDelayedPayment) // if payment status is delayed payment
			{
				orderHeader.PaymentDueDate = DateOnly.FromDateTime(DateTime.Now.AddDays(30)); // update payment due date
            }
			_unitOfWork.OrderHeader.Update(orderHeader); // update order header

            _unitOfWork.OrderHeader.UpdateStatus(OrderVM.OrderHeader.Id, SD.StatusShipped);
            _unitOfWork.Save();

            TempData["Success"] = "Order Shipped successfully";
            return RedirectToAction(nameof(Details), new { orderId = OrderVM.OrderHeader.Id }); // redirect to details page with order id as parameter
        }

		[HttpPost]
		[Authorize(Roles = SD.Role_Admin + "," + SD.Role_Employee)]
		public IActionResult CancelOrder()
		{
			var orderHeader = _unitOfWork.OrderHeader.Get(u => u.Id == OrderVM.OrderHeader.Id); // get order header

			if (orderHeader.PaymentStatus == SD.PaymentStatusApproved) // if payment status is approved
			{
				var options = new RefundCreateOptions // create refund options
				{
					Reason = RefundReasons.RequestedByCustomer, // refund reason
					PaymentIntent = orderHeader.PaymentIntentId // payment intent
				};
				var service = new RefundService(); // create refund service
				Refund refund = service.Create(options); // create refund

				_unitOfWork.OrderHeader.UpdateStatus(orderHeader.Id, SD.StatusCancelled, SD.StatusRefunded);
            } // Neu order da duoc thanh toan thi refund
            else
			{
				_unitOfWork.OrderHeader.UpdateStatus(orderHeader.Id, SD.StatusCancelled, SD.StatusCancelled); // update order status
            }
            _unitOfWork.Save();

            TempData["Success"] = "Order Cancelled successfully";
            return RedirectToAction(nameof(Details), new { orderId = OrderVM.OrderHeader.Id }); // redirect to details page with order id as parameter
        }

		// thanh toan cho order cua Company sau khi Shipped
		[ActionName("Details")]
		[HttpPost]
		public IActionResult Details_PAY_NOW()
		{
			OrderVM.OrderHeader = _unitOfWork.OrderHeader
				.Get(u => u.Id == OrderVM.OrderHeader.Id, includeProperties: "ApplicationUser"); // get order header
			OrderVM.OrderDetail = _unitOfWork.OrderDetail
				.GetAll(u => u.OrderHeaderId == OrderVM.OrderHeader.Id, includeProperties: "Product"); // get all order details

            //stripe logic
            var domain = "https://localhost:7036/";
            var options = new SessionCreateOptions
            {
                SuccessUrl = domain + $"admin/order/PaymentConfirmation?orderHeaderId={OrderVM.OrderHeader.Id}",
                CancelUrl = domain + $"admin/order/details?orderId={OrderVM.OrderHeader.Id}",
                LineItems = new List<SessionLineItemOptions>(),
                Mode = "payment",
            };
            foreach (var item in OrderVM.OrderDetail)
            {
                var sessionLineItem = new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        UnitAmount = (long)(item.Price * 100), // $20.50 => 2050
                        Currency = "usd",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = item.Product.Title
                        }
                    },
                    Quantity = item.Count
                };
                options.LineItems.Add(sessionLineItem);

            } //Create a new session for the payment


            var service = new Stripe.Checkout.SessionService();
            Session session = service.Create(options);
            _unitOfWork.OrderHeader.UpdateStripePaymentID(OrderVM.OrderHeader.Id, session.Id, session.PaymentIntentId); //Update the OrderHeader with the StripePaymentId and PaymentIntentId
            _unitOfWork.Save();
            Response.Headers.Add("Location", session.Url);
            return new StatusCodeResult(303);

        }

        public IActionResult PaymentConfirmation(int orderHeaderId) //Display the order confirmation page
        {
            OrderHeader orderHeader = _unitOfWork.OrderHeader.Get(u => u.Id == orderHeaderId);
            if (orderHeader.PaymentStatus == SD.PaymentStatusDelayedPayment)
            {
                //this is an order by COMPANY
                var service = new SessionService();
                Session session = service.Get(orderHeader.SessionId);

                if (session.PaymentStatus.ToLower() == "paid")
                {
                    _unitOfWork.OrderHeader.UpdateStripePaymentID(orderHeaderId, session.Id, session.PaymentIntentId);
                    _unitOfWork.OrderHeader.UpdateStatus(orderHeaderId, orderHeader.OrderStatus, SD.PaymentStatusApproved);
                    _unitOfWork.Save();
                }
            }

            return View(orderHeaderId);
        }

        #region API CALLS
        [HttpGet]
		public IActionResult GetAll(string status)
		{
			IEnumerable<OrderHeader> objOrderHeaders;

			// get all orders by user id
			if(User.IsInRole(SD.Role_Admin) || User.IsInRole(SD.Role_Employee))
			{
				objOrderHeaders = _unitOfWork.OrderHeader.GetAll(includeProperties: "ApplicationUser").ToList(); // get all orders with user details
            }
			else
			{
				var claimsIdentity = (ClaimsIdentity)User.Identity; // get user id
                var userId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier).Value; // get user id


                objOrderHeaders = _unitOfWork.OrderHeader
					.GetAll(u => u.ApplicationUserId == userId, includeProperties: "ApplicationUser"); // get all orders by user id with user details
            }
			
                switch (status)
			{
				case "pending":
					objOrderHeaders = objOrderHeaders.Where(u => u.PaymentStatus == SD.PaymentStatusPending); // get all orders with payment status delayed payment
					break;
				case "inprocess":
					objOrderHeaders = objOrderHeaders.Where(u => u.OrderStatus == SD.StatusInProcess); // get all orders with order status in process
					break;
				case "completed":
					objOrderHeaders = objOrderHeaders.Where(u => u.OrderStatus == SD.StatusShipped);
					break;
				case "approved":
					objOrderHeaders = objOrderHeaders.Where(u => u.OrderStatus == SD.StatusApproved);
					break;
				default:
					break;
			}

			return Json(new { data = objOrderHeaders });

		}
		
		#endregion
	}
}
