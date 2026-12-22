using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>Shows/Movies page placeholder (S-SHOWS-PAGE skeleton): dark full screen with 6 ghost poster cards cut by the screen bottom. Hidden at start.</summary>
    internal sealed class PageSkeleton
    {
        public readonly View Root;

        public PageSkeleton()
        {
            Root = new View { BackgroundColor = UiKit.Rgb(Theme.SkelBg), Size = new Size(1920, 1080) };
            for (int i = 0; i < Theme.SkelCardX.Length; i++)
                Root.Add(new View
                {
                    BackgroundColor = UiKit.Rgb(Theme.SkelFill), CornerRadius = Theme.SkelRadius,
                    Position = new Position(Theme.SkelCardX[i], Theme.SkelTop), Size = new Size(Theme.SkelCardW, Theme.SkelCardH),
                });
            Root.Hide();
        }
    }
}
