using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using AIOSflix.Tv.Player;

namespace AIOSflix.Tv.Ui
{
    /// <summary>The one play path of the app: picks the episode and start, picks a stream, pushes the player. Callbacks run on the UI thread.</summary>
    public sealed class PlayLauncher
    {
        readonly AppServices _svc;
        readonly OpenedProfile _op;
        bool _opening;

        public PlayLauncher(AppServices svc, OpenedProfile op) { _svc = svc; _op = op; }

        /// <summary>The watch-state item of a card (a series: any episode of it; a movie: itself), else null.</summary>
        public static ResumeItem HintFor(MetaPreview m, IEnumerable<ResumeItem> items) =>
            items.FirstOrDefault(x => x.MetaId == m.Id && (m.Type == "series" || x.VideoId == m.Id));

        /// <summary>Episode and start for a Play press; loads the series meta when meta is null.</summary>
        public async Task<(Video Episode, long StartMs, MetaDetail Meta)> ChooseAsync(MetaPreview m, MetaDetail meta, ResumeItem hint)
        {
            if (meta == null)
                meta = m.Type == "series" ? await _svc.Data.GetMetaAsync(_op, m.Type, m.Id, CancellationToken.None) : new MetaDetail(m, new Video[0]);
            _svc.WatchFor(_op);
            var c = PlayTarget.Choose(meta, m.Type, hint, vid => _svc.Local?.Find(m.Id, vid));
            return (c.Episode, c.StartMs, meta);
        }

        public async Task PlayAsync(MetaPreview m, MetaDetail meta, Video ep, long startMs, Action<string> toast)
        {
            if (_opening) return;
            _opening = true;
            try
            {
                if (m.Type == "series" && ep == null) { toast("No episodes"); return; }
                var streams = await _svc.Data.GetStreamsAsync(_op, m.Type, m.Type == "series" ? ep.Id : m.Id, CancellationToken.None);
                var pick = StreamPicker.Pick(streams);
                if (pick.AutoPick == null) { toast(pick.NoPlayableReason); return; }
                _svc.WatchFor(_op);
                _svc.Local?.Describe(m.Id, m.Name, m.Poster);
                _svc.Images.CancelQueued(ImagePriority.Prefetch); // the player needs the network
                _svc.Push(new PlayerScreen(_svc, new PlayRequest(_op, m.Type, m.Id, m.Name, m.Type == "series" ? meta : null, ep, pick, startMs)));
            }
            catch (Exception ex) { toast(AppServices.Message(ex)); }
            finally { _opening = false; }
        }

        public async Task ChooseAndPlayAsync(MetaPreview m, MetaDetail meta, ResumeItem hint, Action<string> toast)
        {
            if (_opening) return;
            try
            {
                var c = await ChooseAsync(m, meta, hint);
                await PlayAsync(m, c.Meta, c.Episode, c.StartMs, toast);
            }
            catch (Exception ex) { toast(AppServices.Message(ex)); }
        }
    }
}
