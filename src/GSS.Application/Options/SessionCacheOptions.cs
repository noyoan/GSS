namespace GSS.Application.Options;
public class SessionCacheOptions
{
    public TimeSpan Ttl { get; set; } = TimeSpan.FromSeconds(60);
}