using System.ComponentModel.DataAnnotations;

namespace He_Thong_Cham_Cong.Models;

public enum AttendanceStatus
{
    [Display(Name = "Đúng giờ")]
    OnTime = 1,

    [Display(Name = "Đi muộn")]
    Late = 2,

    [Display(Name = "Về sớm")]
    EarlyLeave = 3,

    [Display(Name = "Nghỉ phép")]
    Leave = 4,

    [Display(Name = "Đi muộn và về sớm")]
    LateAndEarly = 5
}
