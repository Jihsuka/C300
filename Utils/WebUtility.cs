using C300.Submissions;
using System.Text;

namespace C300.Utils;

public static class EmailServiceExtensions
{
    public static System.Net.Mail.AlternateView CreateAlternateViewFromString(this string plainText, string? contentType, string mediaType)
    {
        return System.Net.Mail.AlternateView.CreateAlternateViewFromString(plainText, null, mediaType);
    }
}
