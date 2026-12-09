using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Varify.Internal;

internal static class TrackingSnippet
{
    // JavaScriptEncoder.Default escapes <, >, &, ' and ", so no slug can close the script element.
    private static readonly JsonWriterOptions _writerOptions = new() { Encoder = JavaScriptEncoder.Default };

    /// <summary>
    /// Hands each exposure to <c>window.varify.trackServerSide</c>, or queues it in <c>window.varify.serverSideQueue</c>
    /// until varify.js loads and drains it. varify.js applies consent before anything is sent. It tracks every call, so
    /// when separately rendered fragments each bring a snippet, the first exposure per experiment on the page wins.
    /// </summary>
    public static string Render(IReadOnlyList<Tracking> exposures, string? nonce)
    {
        if (exposures.Count == 0)
        {
            return "";
        }

        var nonceAttribute = string.IsNullOrEmpty(nonce) ? "" : " nonce=\"" + WebUtility.HtmlEncode(nonce) + "\"";

        return "<script" + nonceAttribute + ">(function(w,p){var v=w.varify=w.varify||{},"
            + "s=w.varifyServerSideExposed=w.varifyServerSideExposed||{};p.forEach(function(e){"
            + "if(s[e.experiment.id]){return}s[e.experiment.id]=1;"
            + "if(typeof v.trackServerSide==='function'){v.trackServerSide(e)}"
            + "else{(v.serverSideQueue=v.serverSideQueue||[]).push(e)}})})(window," + Payloads(exposures) + ");</script>";
    }

    private static string Payloads(IReadOnlyList<Tracking> exposures)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, _writerOptions))
        {
            writer.WriteStartArray();
            foreach (var exposure in exposures)
            {
                writer.WriteStartObject();
                writer.WriteStartObject("experiment");
                writer.WriteNumber("id", exposure.ExperimentId);
                writer.WriteString("name", exposure.ExperimentName);
                writer.WriteEndObject();
                writer.WriteStartObject("variation");
                if (exposure.VariationId == 0)
                {
                    writer.WriteNull("id");
                    writer.WriteNull("name");
                }
                else
                {
                    writer.WriteNumber("id", exposure.VariationId);
                    writer.WriteString("name", exposure.VariationName);
                }

                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
