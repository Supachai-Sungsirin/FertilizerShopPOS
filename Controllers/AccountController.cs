using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FertilizerShop.Models;
using FertilizerShop.Models.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace FertilizerShop.Controllers;

public class AccountController : Controller
{
    private readonly FertilizershopdbContext _db;

    public AccountController(FertilizershopdbContext db)
    {
        _db = db;
    }
    public IActionResult Login()
    {
        return View();
    }
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (ModelState.IsValid)
        {
            // 1. ค้นหา User จาก EmployeeId และ Password (ในโปรเจคจริงควรใช้การ Hash Password)
            var user = _db.Users
                .Include(u => u.Role) // โหลดข้อมูล Role มาด้วย
                .FirstOrDefault(u => u.EmployeeId == model.EmployeeId && u.PasswordHash == model.Password);

            if (user != null)
            {
                if (!(user.IsActive ?? true))
                {
                    ModelState.AddModelError("", "บัญชีนี้ถูกระงับการใช้งาน");
                    return View(model);
                }

                // 2. สร้าง Claims เพื่อเก็บข้อมูลสิทธิ์ของผู้ใช้ใน Session
                var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FirstName),
                new Claim(ClaimTypes.Role, user.Role.RoleName) // เก็บชื่อ Role (Owner, Manager, Cashier)
            };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                // 3. ทำการ Sign-in เข้าสู่ระบบ
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity));

                // 4. Redirect ไปยังหน้า Dashboard หรือหน้าหลักตาม Role
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "รหัสพนักงานหรือรหัสผ่านไม่ถูกต้อง");
        }
        return View(model);
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }

    public IActionResult RegisterCustomer()
    {
        return View();
    }

    [HttpPost]
    public IActionResult RegisterCustomer(Customer customerData)
    {
        if (ModelState.IsValid)
        {
            // ตรวจสอบว่าเบอร์โทรนี้เคยสมัครไปหรือยัง
            var existingCustomer = _db.Customers.FirstOrDefault(c => c.Phone == customerData.Phone);
            if (existingCustomer != null)
            {
                ModelState.AddModelError("Phone", "เบอร์โทรศัพท์นี้เป็นสมาชิกอยู่แล้ว");
                return View("Register", customerData);
            }

            // สร้าง Object ลูกค้าใหม่ตาม DB ล่าสุด
            Customer newCustomer = new Customer
            {
                FullName = customerData.FullName,
                Phone = customerData.Phone,
                RewardPoints = 0,           // เริ่มต้นที่ 0 แต้ม
                TotalWeightBought = 0,      // เริ่มต้นที่ 0 ตัน
                CreatedAt = DateTime.Now
            };

            _db.Customers.Add(newCustomer);
            _db.SaveChanges();

            // เมื่อสมัครเสร็จ อาจจะส่งไปหน้าประวัติ หรือหน้าแจ้งเตือนสำเร็จ
            return RedirectToAction("Login");
        }
        return View(customerData);
    }
    // GET: /Account/RegisterStaff
    public IActionResult RegisterStaff()
    {
        // ในอนาคตควรเช็คสิทธิ์ตรงนี้: if (!User.IsInRole("Owner")) return Forbid();
        return View();
    }

    // POST: /Account/RegisterStaff
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RegisterStaff(User formData)
    {
        if (ModelState.IsValid)
        {
            // 1. ตรวจสอบว่ารหัสพนักงานซ้ำไหม
            var isDuplicate = _db.Users.Any(u => u.EmployeeId == formData.EmployeeId);
            if (isDuplicate)
            {
                ModelState.AddModelError("EmployeeId", "รหัสพนักงานนี้มีอยู่ในระบบแล้ว");
                return View(formData);
            }

            // 2. สร้างพนักงานใหม่บันทึกลงตาราง Users
            User newStaff = new User
            {
                EmployeeId = formData.EmployeeId,
                FirstName = formData.FirstName,
                LastName = formData.LastName,
                PasswordHash = formData.PasswordHash, // เพื่อความง่ายตอนนี้เก็บตรงๆ (แต่ควร Hash)
                RoleId = formData.RoleId,
                IsActive = true
            };

            _db.Users.Add(newStaff);
            _db.SaveChanges();

            // เมื่อบันทึกสำเร็จ ให้กลับไปหน้ารายชื่อพนักงาน
            return RedirectToAction("Users");
        }

        return View(formData);
    }

    [Authorize(Roles = "Owner")]
    public IActionResult Users()
    {
        var users = _db.Users.ToList();
        return View(users);
    }



    public IActionResult Edit(int UID)
    {
        var user = _db.Users.FirstOrDefault(u => u.UserId == UID);

        if (user == null)
            return NotFound();

        return View(user);
    }

    [HttpPost]
    public IActionResult Edit(User data)
    {
        if (!ModelState.IsValid)
            return View(data);

        var user = _db.Users.FirstOrDefault(u => u.UserId == data.UserId);

        if (user == null)
            return NotFound();

        // อัปเดตข้อมูลตามคอลัมน์ใหม่
        user.EmployeeId = data.EmployeeId;
        user.FirstName = data.FirstName;
        user.LastName = data.LastName;
        user.PasswordHash = data.PasswordHash;
        user.RoleId = data.RoleId;
        user.IsActive = data.IsActive;

        _db.SaveChanges();

        return RedirectToAction("Users");
    }

    public IActionResult Delete(int UID)
    {
        var user = _db.Users.FirstOrDefault(u => u.UserId == UID);

        if (user == null)
            return NotFound();

        _db.Users.Remove(user);
        _db.SaveChanges();

        return RedirectToAction("Users");
    }
}