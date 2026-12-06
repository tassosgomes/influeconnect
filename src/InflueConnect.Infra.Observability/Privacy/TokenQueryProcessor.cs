using System.Diagnostics;
using OpenTelemetry;

namespace InflueConnect.Infra.Observability.Privacy;

internal sealed class TokenQueryProcessor : BaseProcessor<Activity>
{
    private static readonly string[] UrlTags = ["url.full", "http.url", "http.target"];

    public override void OnEnd(Activity activity)
    {
        if (activity.GetTagItem("url.query") is string query && TokenQuery.ContainsToken(query))
        {
            activity.SetTag("url.query", null);
        }

        foreach (var tag in UrlTags)
        {
            if (activity.GetTagItem(tag) is string url)
            {
                activity.SetTag(tag, TokenQuery.ScrubUrl(url));
            }
        }
    }
}
