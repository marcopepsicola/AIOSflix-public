using AIOSflix.Core.Data;

namespace AIOSflix.Core.Title
{
    /// <summary>Texts of the title page.</summary>
    public static class TitleText
    {
        /// <summary>The Play button label: Play / Resume, with the episode for a series (own choice: "S{s}:E{e}" only past season 1).</summary>
        public static string PlayLabel(string type, Video ep, long startMs)
        {
            string verb = startMs > 0 ? "Resume" : "Play";
            if (type != "series" || ep == null || ep.Episode == null) return verb;
            if (ep.Season == null || ep.Season == 1) return verb + " Episode " + ep.Episode;
            return verb + " S" + ep.Season + ":E" + ep.Episode;
        }
    }
}
