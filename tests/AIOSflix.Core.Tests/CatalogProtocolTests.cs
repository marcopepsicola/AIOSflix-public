using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using AIOSflix.Core.Data;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class CatalogProtocolTests
    {
        static readonly Uri Server = new Uri("https://aio.example.test/");
        static readonly OpenedProfile P = new OpenedProfile("u1", "enc");
        static readonly CatalogDef C = new CatalogDef("movie", "top", "Top", new CatalogExtra[0]);
        const string Root = "https://aio.example.test/stremio/u1/enc/catalog/movie/top";

        static string Body(int n, string tail = "")
        {
            var sb = new StringBuilder("{\"metas\":[");
            for (var i = 0; i < n; i++) sb.Append(i > 0 ? "," : "").Append("{\"id\":\"tt").Append(i).Append("\",\"type\":\"movie\",\"name\":\"M").Append(i).Append("\"}");
            return sb.Append("]").Append(tail).Append("}").ToString();
        }

        [Fact]
        public void UrlNoExtraSkipAndEncodedExtras()
        {
            Assert.Equal(Root + ".json", AddonUrls.Catalog(Server, P, C));
            Assert.Equal(Root + ".json", AddonUrls.Catalog(Server, P, C, 0, null, null));
            Assert.Equal(Root + "/skip=100.json", AddonUrls.Catalog(Server, P, C, 100));
            Assert.Equal(Root + "/skip=100&genre=Sci%20Fi.json", AddonUrls.Catalog(Server, P, C, 100, "Sci Fi", null));
            Assert.Equal(Root + "/genre=Sci%20Fi&search=a%26b%20c.json", AddonUrls.Catalog(Server, P, C, 0, "Sci Fi", "a&b c"));
        }

        [Theory]
        [InlineData(100, true)]
        [InlineData(99, false)]
        public void HasMoreIsFullPage(int n, bool more)
        {
            var pg = AioJson.CatalogPage(Body(n));
            Assert.Equal(n, pg.Metas.Count);
            Assert.Equal(more, pg.HasMore);
        }

        [Fact]
        public void CacheFieldsPresentAndAbsent()
        {
            var a = AioJson.CatalogPage(Body(1, ",\"cacheMaxAge\":3600,\"staleRevalidate\":600,\"staleError\":86400"));
            Assert.Equal(3600, a.CacheMaxAge); Assert.Equal(600, a.StaleRevalidate); Assert.Equal(86400, a.StaleError);
            var b = AioJson.CatalogPage(Body(1));
            Assert.Null(b.CacheMaxAge); Assert.Null(b.StaleRevalidate); Assert.Null(b.StaleError);
        }

        [Fact]
        public void ExtraArrayAndLegacyNames()
        {
            var m = AioJson.Manifest("{\"id\":\"a\",\"name\":\"A\",\"catalogs\":[" +
                "{\"type\":\"movie\",\"id\":\"x\",\"extra\":[{\"name\":\"genre\",\"isRequired\":true,\"options\":[\"Drama\",\"Sci Fi\"]},{\"name\":\"skip\"}]}," +
                "{\"type\":\"movie\",\"id\":\"y\",\"extraSupported\":[\"search\",\"skip\"],\"extraRequired\":[\"search\"]}]}");
            var x = m.Catalogs[0].Extra;
            Assert.True(x.Single(e => e.Name == "genre").IsRequired);
            Assert.Equal(new[] { "Drama", "Sci Fi" }, x.Single(e => e.Name == "genre").Options);
            Assert.False(x.Single(e => e.Name == "skip").IsRequired);
            var y = m.Catalogs[1].Extra;
            Assert.True(y.Single(e => e.Name == "search").IsRequired);
            Assert.False(y.Single(e => e.Name == "skip").IsRequired);
        }

        [Fact]
        public void LogoAndBackgroundKept()
        {
            var pg = AioJson.CatalogPage("{\"metas\":[{\"id\":\"t\",\"type\":\"movie\",\"name\":\"T\",\"logo\":\"http://l/logo.png\",\"background\":\"http://l/bg.jpg\"}]}");
            Assert.Equal("http://l/logo.png", pg.Metas[0].Logo);
            Assert.Equal("http://l/bg.jpg", pg.Metas[0].Background);
        }

        [Fact]
        public void DemoSkipsAndPages()
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "catproto-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, "metas"));
            try
            {
                File.WriteAllText(Path.Combine(dir, "metas", "top.json"), Body(150));
                var d = new DemoDataSource(dir);
                var p1 = d.GetPageAsync(P, C, new CatalogQuery(), CancellationToken.None).Result;
                Assert.Equal(100, p1.Metas.Count); Assert.True(p1.HasMore);
                var p2 = d.GetPageAsync(P, C, new CatalogQuery(100), CancellationToken.None).Result;
                Assert.Equal(50, p2.Metas.Count); Assert.False(p2.HasMore);
                Assert.Equal("tt100", p2.Metas[0].Id);
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
