using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using FertilizerShop.Models;

namespace FertilizerShop.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity.IsAuthenticated)
        {
            if (User.IsInRole("Owner"))
            {
                return RedirectToAction("OwnerDashboard");
            }
            else if (User.IsInRole("Manager"))
            {
                return RedirectToAction("ManagerDashboard");
            }
            else if (User.IsInRole("Cashier"))
            {
                return RedirectToAction("POS", "Sales"); // ส่งไปหน้าขายของแคชเชียร์
            }
        }
        return View(); // หน้าสำหรับบุคคลทั่วไปหรือยังไม่ได้ Login
    }

    public IActionResult OwnerDashboard()
    {
        return View();
    }


    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
