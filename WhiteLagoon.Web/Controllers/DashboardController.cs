using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using WhiteLagoon.Application.Services.Interfase;
using WhiteLagoon.Web.ViewModels;
using WhiteLagoonApplication.Common.Interfaces;
using WhiteLagoonApplication.Common.Utility;

namespace WhiteLagoon.Web.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IDashboardServices _dashboardServices;
        public DashboardController(IDashboardServices dashboardServices)
        {
            _dashboardServices = dashboardServices;
        }
        public IActionResult Index()
        {
            return View();
        }
        public async Task<IActionResult> GetTotalBookingRadialChartData()
        {
            return Json(await _dashboardServices.GetTotalBookingRadialChartData());
        }
        public async Task<IActionResult> GetRevenueChartData()
        {
            return Json(await _dashboardServices.GetRevenueChartData());


        }
        public async Task<IActionResult> GetRegisteredUserRadialChartData()
        {
            return Json(await _dashboardServices.GetRegisteredUserRadialChartData());

        }

        public async Task<IActionResult> GetBookingPieChartData()
        {
            return Json(await _dashboardServices.GetBookingPieChartData());


        }

        public async Task<IActionResult> GetMemberAndBookingLineChartData()
        {

            return Json(await _dashboardServices.GetMemberAndBookingLineChartData());

        }

    }
}
