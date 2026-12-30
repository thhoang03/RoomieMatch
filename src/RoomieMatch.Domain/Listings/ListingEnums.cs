namespace RoomieMatch.Domain.Listings;

public enum RoomStatus
{
    Vacant = 1,
    Reserved = 2,
    Occupied = 3,
    Maintenance = 4
}

public enum HoaLacArea
{
    TanXa = 1,
    ThachHoa = 2,
    PhuHuu = 3,
    BinhYen = 4
}

public enum RoomMediaType
{
    Image = 1,
    WalkthroughVideo = 2
}

public static class HoaLacAreaExtensions
{
    public static string ToDisplayName(this HoaLacArea area) => area switch
    {
        HoaLacArea.TanXa => "Tân Xã",
        HoaLacArea.ThachHoa => "Thạch Hòa",
        HoaLacArea.PhuHuu => "Phú Hữu",
        HoaLacArea.BinhYen => "Bình Yên",
        _ => area.ToString()
    };
}
