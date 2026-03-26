using System.ComponentModel.DataAnnotations;

    
namespace FertilizerShop.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "กรุณากรอกรหัสพนักงาน")]
        public required string EmployeeId { get; set; }

        [Required(ErrorMessage = "กรุณากรอกรหัสผ่าน")]
        [DataType(DataType.Password)]
        public required string Password { get; set; }
    }
}   
