namespace WedInvite.Web.Models;

public enum VenueSide
{
    Groom = 0,
    Bride = 1,
}

public enum AttendanceStatus
{
    Yes = 0,
    Tentative = 1,
    No = 2,
}

public enum GuestSaveResult
{
    Saved = 0,
    SlugTaken = 1,
    NotFound = 2,
}
