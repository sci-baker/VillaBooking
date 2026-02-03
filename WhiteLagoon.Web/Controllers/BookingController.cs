using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Syncfusion.DocIO;
using Syncfusion.DocIO.DLS;
using Syncfusion.DocIORenderer;
using Syncfusion.Drawing;
using Syncfusion.Pdf;
using System.Security.Claims;
using WhiteLagoon.Application.Common.Interfaces;

using WhiteLagoon.Application.Services.Interfase;
using WhiteLagoon.Domain.Entities;
using WhiteLagoonApplication.Common.Utility;

namespace WhiteLagoon.Web.Controllers
{
    public class BookingController : Controller
    {
        private readonly IBookingService _bookingService;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IVillaService _villaService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IVillaNumberService _villaNumberService;

        public BookingController(IBookingService bookingService,
            IVillaService villaService, IVillaNumberService villaNumberService,
            IWebHostEnvironment webHostEnvironment, UserManager<ApplicationUser> userManager
            )
        {
            _userManager = userManager;
            _villaService = villaService;
            _villaNumberService = villaNumberService;
            _bookingService = bookingService;
            _webHostEnvironment = webHostEnvironment;
        }

        [Authorize]
        public IActionResult Index()
        {
            return View();
        }

        [Authorize]
        public IActionResult FinalizeBooking(int villaId, DateOnly checkInDate, int nights)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var userId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier).Value;

            ApplicationUser user = _userManager.FindByIdAsync(userId).GetAwaiter().GetResult();

            Booking booking = new()
            {
                VillaId = villaId,
                Villa = _villaService.GetVillaById(villaId),
                CheckInDate = checkInDate,
                Nights = nights,
                CheckOutDate = checkInDate.AddDays(nights),
                UserId = userId,
                Phone = user.PhoneNumber,
                Email = user.Email,
                Name = user.Name
            };
            booking.TotalCost = booking.Villa.Price * nights;
            return View(booking);
        }

        [Authorize]
        [HttpPost]
        public IActionResult FinalizeBooking(Booking booking)
        {
            var villa = _villaService.GetVillaById(booking.VillaId);
            booking.TotalCost = villa.Price * booking.Nights;
            booking.Status = SD.StatusPending;
            booking.BookingDate = DateTime.Now;

            if (!_villaService.IsVillaAvailableByDate(villa.Id, booking.Nights, booking.CheckInDate))
            {
                TempData["error"] = "Room has been sold out!";
                return RedirectToAction(nameof(FinalizeBooking), new
                {
                    villaId = booking.VillaId,
                    checkInDate = booking.CheckInDate,
                    nights = booking.Nights
                });
            }

            // إنشاء الحجز في قاعدة البيانات
            _bookingService.CreateBooking(booking);

            // بدلاً من التوجه لـ Stripe، نتوجه مباشرة لصفحة التأكيد
            return RedirectToAction(nameof(BookingConfirmation), new { bookingId = booking.Id });
        }

        [Authorize]
        public IActionResult BookingConfirmation(int bookingId)
        {
            Booking bookingFromDb = _bookingService.GetBookingById(bookingId);

            // بما أننا لا نستخدم Stripe، سنقوم بتحديث الحالة يدوياً فور الوصول لهذه الصفحة
            if (bookingFromDb.Status == SD.StatusPending)
            {
                // تحديث الحالة إلى Approved مباشرة وتعيين رقم دفع وهمي
                _bookingService.UpdateStatus(bookingFromDb.Id, SD.StatusApproved, 0);
                _bookingService.UpdateStripePaymentID(bookingFromDb.Id, "Manual_Payment_Success", "PI_Manual_Success");

                // إرسال الإيميل
               // _emailService.SendEmailAsync(bookingFromDb.Email, "Booking Confirmation - White Lagoon", "<p>Your booking has been confirmed. Booking ID - " + bookingFromDb.Id + "</p>");
            }

            return View(bookingId);
        }

        [Authorize]
        public IActionResult BookingDetails(int bookingId)
        {
            Booking bookingFromDb = _bookingService.GetBookingById(bookingId);

            if (bookingFromDb.VillaNumber == 0 && bookingFromDb.Status == SD.StatusApproved)
            {
                var availableVillaNumber = AssignAvailableVillaNumberByVilla(bookingFromDb.VillaId);

                bookingFromDb.VillaNumbers = _villaNumberService.GetAllVillaNumbers()
                    .Where(u => u.VillaId == bookingFromDb.VillaId && availableVillaNumber.Any(x => x == u.Villa_Number))
                    .ToList();
            }

            return View(bookingFromDb);
        }

        [HttpPost]
        [Authorize]
        public IActionResult GenerateInvoice(int id, string downloadType)
        {
            // (بقي هذا الجزء كما هو لأنه يعتمد على Syncfusion ولا علاقة له بـ Stripe)
            string basePath = _webHostEnvironment.WebRootPath;
            WordDocument document = new WordDocument();
            string dataPath = basePath + @"/exports/BookingDetails.docx";
            using FileStream fileStream = new(dataPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            document.Open(fileStream, FormatType.Automatic);

            Booking bookingFromDb = _bookingService.GetBookingById(id);

            // تعبئة بيانات الملف...
            UpdateDocumentTemplate(document, bookingFromDb);

            using DocIORenderer renderer = new();
            MemoryStream stream = new();
            if (downloadType == "word")
            {
                document.Save(stream, FormatType.Docx);
                stream.Position = 0;
                return File(stream, "application/docx", "BookingDetails.docx");
            }
            else
            {
                PdfDocument pdfDocument = renderer.ConvertToPDF(document);
                pdfDocument.Save(stream);
                stream.Position = 0;
                return File(stream, "application/pdf", "BookingDetails.pdf");
            }
        }

        // دالة مساعدة لتنظيف الكود الخاص بـ GenerateInvoice
        private void UpdateDocumentTemplate(WordDocument document, Booking booking)
        {
            document.Replace("xx_customer_name", booking.Name, false, true);
            document.Replace("xx_customer_phone", booking.Phone, false, true);
            document.Replace("xx_customer_email", booking.Email, false, true);
            document.Replace("XX_BOOKING_NUMBER", "BOOKING ID - " + booking.Id, false, true);
            document.Replace("XX_BOOKING_DATE", "BOOKING DATE - " + booking.BookingDate.ToShortDateString(), false, true);
            document.Replace("xx_payment_date", booking.PaymentDate.ToShortDateString(), false, true);
            document.Replace("xx_checkin_date", booking.CheckInDate.ToShortDateString(), false, true);
            document.Replace("xx_checkout_date", booking.CheckOutDate.ToShortDateString(), false, true);
            document.Replace("xx_booking_total", booking.TotalCost.ToString("c"), false, true);

            // إنشاء الجدول (كما في كودك الأصلي)
            WTable table = CreateInvoiceTable(document, booking);
            TextBodyPart bodyPart = new(document);
            bodyPart.BodyItems.Add(table);
            document.Replace("<ADDTABLEHERE>", bodyPart, false, false);
        }

        private WTable CreateInvoiceTable(WordDocument document, Booking booking)
        {
            WTable table = new(document);
            table.TableFormat.Borders.LineWidth = 1f;
            table.TableFormat.Borders.Color = Color.Black;
            int rows = booking.VillaNumber > 0 ? 3 : 2;
            table.ResetCells(rows, 4);

            // الصف الأول (العناوين)
            table.Rows[0].Cells[0].AddParagraph().AppendText("NIGHTS");
            table.Rows[0].Cells[1].AddParagraph().AppendText("VILLA");
            table.Rows[0].Cells[2].AddParagraph().AppendText("PRICE PER NIGHT");
            table.Rows[0].Cells[3].AddParagraph().AppendText("TOTAL");

            // الصف الثاني (البيانات)
            table.Rows[1].Cells[0].AddParagraph().AppendText(booking.Nights.ToString());
            table.Rows[1].Cells[1].AddParagraph().AppendText(booking.Villa.Name);
            table.Rows[1].Cells[2].AddParagraph().AppendText((booking.TotalCost / booking.Nights).ToString("c"));
            table.Rows[1].Cells[3].AddParagraph().AppendText(booking.TotalCost.ToString("c"));

            if (booking.VillaNumber > 0)
            {
                table.Rows[2].Cells[1].AddParagraph().AppendText("Villa Number - " + booking.VillaNumber.ToString());
            }

            return table;
        }

        [HttpPost]
        [Authorize(Roles = SD.Role_Admin)]
        public IActionResult CheckIn(Booking booking)
        {
            _bookingService.UpdateStatus(booking.Id, SD.StatusCheckedIn, booking.VillaNumber);
            TempData["Success"] = "Booking Updated Successfully.";
            return RedirectToAction(nameof(BookingDetails), new { bookingId = booking.Id });
        }

        [HttpPost]
        [Authorize(Roles = SD.Role_Admin)]
        public IActionResult CheckOut(Booking booking)
        {
            _bookingService.UpdateStatus(booking.Id, SD.StatusCompleted, booking.VillaNumber);
            TempData["Success"] = "Booking Completed Successfully.";
            return RedirectToAction(nameof(BookingDetails), new { bookingId = booking.Id });
        }

        [HttpPost]
        [Authorize(Roles = SD.Role_Admin)]
        public IActionResult CancelBooking(Booking booking)
        {
            _bookingService.UpdateStatus(booking.Id, SD.StatusCancelled, 0);
            TempData["Success"] = "Booking Cancelled Successfully.";
            return RedirectToAction(nameof(BookingDetails), new { bookingId = booking.Id });
        }

        private List<int> AssignAvailableVillaNumberByVilla(int villaId)
        {
            List<int> availableVillaNumbers = new();
            var villaNumbers = _villaNumberService.GetAllVillaNumbers().Where(u => u.VillaId == villaId);
            var checkedInVilla = _bookingService.GetCheckedInVillaNumbers(villaId);

            foreach (var villaNumber in villaNumbers)
            {
                if (!checkedInVilla.Contains(villaNumber.Villa_Number))
                {
                    availableVillaNumbers.Add(villaNumber.Villa_Number);
                }
            }
            return availableVillaNumbers;
        }

        #region API Calls
        [HttpGet]
        [Authorize]
        public IActionResult GetAll(string status)
        {
            IEnumerable<Booking> objBookings;
            string userId = "";
            if (string.IsNullOrEmpty(status)) status = "";

            if (!User.IsInRole(SD.Role_Admin))
            {
                var claimsIdentity = (ClaimsIdentity)User.Identity;
                userId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier).Value;
            }

            objBookings = _bookingService.GetAllBookings(userId, status);
            return Json(new { data = objBookings });
        }
        #endregion
    }
}