using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Playback;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class SubtitleTests
    {
        const string Srt = "1\n00:00:01,000 --> 00:00:03,000\nHello\n\n2\n00:00:04,500 --> 00:00:06,000\nWorld\n";

        [Fact]
        public void SrtBasic()
        {
            var c = SubtitleParser.Parse(Srt);
            Assert.Equal(2, c.Count);
            Assert.Equal(1000, c[0].StartMs); Assert.Equal(3000, c[0].EndMs); Assert.Equal("Hello", c[0].Text);
            Assert.Equal(4500, c[1].StartMs);
        }

        [Fact]
        public void CrlfAndBom()
        {
            var c = SubtitleParser.Parse("\uFEFF" + Srt.Replace("\n", "\r\n"));
            Assert.Equal(2, c.Count); Assert.Equal("Hello", c[0].Text);
            Assert.Equal(2, SubtitleParser.Parse(Srt.Replace("\n", "\r")).Count);
        }

        [Fact]
        public void MultiLineJoined()
        {
            var c = SubtitleParser.Parse("1\n00:00:01,000 --> 00:00:03,000\nLine one\nLine two\n");
            Assert.Equal("Line one\nLine two", c[0].Text);
        }

        [Fact]
        public void TagsAndEntitiesStripped()
        {
            var c = SubtitleParser.Parse("1\n00:00:01,000 --> 00:00:03,000\n{\\an8}<i>Hi</i> <font color=\"red\">there</font> &amp; <b>you</b> &lt;3&nbsp;ok &gt;\n");
            Assert.Equal("Hi there & you <3 ok >", c[0].Text);
        }

        [Fact]
        public void Vtt()
        {
            string v = "WEBVTT\n\nNOTE a comment\nmore\n\nSTYLE\n::cue { color: red }\n\nREGION\nid:x\n\nintro\n00:01.000 --> 00:02.500 align:start position:10%\n<v Bob>Hi <00:01.500>there</v>\n\n01:00:00.000 --> 01:00:01.000\n<c.yellow>Late</c>\n";
            var c = SubtitleParser.Parse(v);
            Assert.Equal(2, c.Count);
            Assert.Equal(1000, c[0].StartMs); Assert.Equal(2500, c[0].EndMs); Assert.Equal("Hi there", c[0].Text);
            Assert.Equal(3600000, c[1].StartMs); Assert.Equal("Late", c[1].Text);
        }

        [Fact]
        public void MalformedSkippedAndNeverThrows()
        {
            var c = SubtitleParser.Parse("1\nnot a time\ntext\n\n2\n00:00:01,000 --> 00:00:02,000\nOk\n\n3\n00:00:0x --> broken\nzz\n");
            Assert.Single(c); Assert.Equal("Ok", c[0].Text);
            Assert.Empty(SubtitleParser.Parse(null)); Assert.Empty(SubtitleParser.Parse("\0\0 garbage"));
        }

        [Fact]
        public void SortedByStartStable()
        {
            var c = SubtitleParser.Parse("1\n00:00:05,000 --> 00:00:06,000\nB1\n\n2\n00:00:01,000 --> 00:00:02,000\nA\n\n3\n00:00:05,000 --> 00:00:06,000\nB2\n");
            Assert.Equal(new[] { "A", "B1", "B2" }, c.Select(x => x.Text));
        }

        [Fact]
        public void TextAtBoundariesAndOverlap()
        {
            var t = new SubtitleTrack(SubtitleParser.Parse("1\n00:00:01,000 --> 00:00:03,000\nA\n\n2\n00:00:02,000 --> 00:00:04,000\nB\n"));
            Assert.Equal("", t.TextAt(999));
            Assert.Equal("A", t.TextAt(1000));
            Assert.Equal("A\nB", t.TextAt(2500));
            Assert.Equal("B", t.TextAt(3000));
            Assert.Equal("", t.TextAt(4000));
            Assert.Equal("", new SubtitleTrack(null).TextAt(5));
        }

        [Fact]
        public void DecodeLatin1FallbackAndUtf8Bom()
        {
            Assert.Equal("caf\u00E9", SubtitleParser.Decode(new byte[] { 0x63, 0x61, 0x66, 0xE9 }));
            Assert.Equal("caf\u00E9", SubtitleParser.Decode(new byte[] { 0xEF, 0xBB, 0xBF, 0x63, 0x61, 0x66, 0xC3, 0xA9 }));
            Assert.Equal("caf\u00E9", SubtitleParser.Decode(new byte[] { 0x63, 0x61, 0x66, 0xC3, 0xA9 }));
            Assert.Equal("hi", SubtitleParser.Decode(new byte[] { 0xFF, 0xFE, 0x68, 0, 0x69, 0 }));
            Assert.Equal("hi", SubtitleParser.Decode(new byte[] { 0xFE, 0xFF, 0, 0x68, 0, 0x69 }));
        }

        [Fact]
        public void DisplayEmbeddedExpiry()
        {
            var d = new SubtitleDisplay();
            d.ShowEmbedded("Hey", 2000, 100);
            Assert.Equal("Hey", d.Text(0, 2099));
            Assert.Equal("", d.Text(0, 2100));
            d.ShowEmbedded("Stay", 0, 100); Assert.Equal("Stay", d.Text(0, 999999));
            d.Clear(); Assert.Equal("", d.Text(0, 100));
        }

        [Fact]
        public void DisplayExternalWinsOverEmbedded()
        {
            var d = new SubtitleDisplay();
            d.ShowEmbedded("emb", 0, 0);
            d.SetCues(SubtitleParser.Parse(Srt));
            Assert.Equal("Hello", d.Text(1500, 0)); Assert.Equal("", d.Text(0, 0));
            d.Clear(); Assert.Equal("", d.Text(1500, 0));
        }

        class Fake : HttpMessageHandler
        {
            public string LastUrl; public HttpStatusCode Code = HttpStatusCode.OK;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
            {
                LastUrl = r.RequestUri.ToString();
                return Task.FromResult(new HttpResponseMessage(Code) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes(Srt)) });
            }
        }

        [Fact]
        public async Task LoadAsyncOverHttp()
        {
            var h = new Fake();
            var c = await SubtitleLoader.LoadAsync("https://x.test/s.srt", new HttpClient(h), CancellationToken.None);
            Assert.Equal(2, c.Count); Assert.Equal("https://x.test/s.srt", h.LastUrl);
        }

        [Fact]
        public async Task LoadAsyncHttpErrorPropagates()
        {
            var h = new Fake { Code = HttpStatusCode.NotFound };
            await Assert.ThrowsAsync<HttpRequestException>(() => SubtitleLoader.LoadAsync("http://x.test/s.srt", new HttpClient(h), CancellationToken.None));
        }

        [Fact]
        public async Task LoadAsyncDemoFile()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "demo", "subs", "demo.srt");
            var c = await SubtitleLoader.LoadAsync(path, new HttpClient(new Fake()), CancellationToken.None);
            Assert.Equal(3, c.Count); Assert.Equal("This is a demo subtitle.", c[0].Text);
        }
    }
}
