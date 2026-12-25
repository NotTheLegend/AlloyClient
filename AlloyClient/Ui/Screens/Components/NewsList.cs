using AlloyClient.Data;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Screens.Components;

public sealed class NewsList(ScrollableContainerConfig config) : ScrollableContainerV(config) {

    public const int ListWidth = 408;

    private const int Gap = 5;
    private const int LargeHeight = 259;
    private const int SmallWidth = (ListWidth - Gap) / 2;
    private const int SmallHeight = 252;

    public void SetNews(NewsItem[] news) {
        Content.RemoveChildren();

        var x = 0;
        var y = 0;
        var rowHeight = 0;
        foreach (var item in news) {
            NewsView view = item.Type switch {
                NewsType.Large => new NewsPicture(item, ListWidth, LargeHeight),
                NewsType.Small => new NewsPicture(item, SmallWidth, SmallHeight),
                _ => new NewsLine(item, ListWidth)
            };

            if (x + view.Width > ListWidth) {
                x = 0;
                y += rowHeight + Gap;
                rowHeight = 0;
            }

            view.X = x;
            view.Y = y;
            Content.AddChild(view);
            x += view.Width + Gap;
            rowHeight = Math.Max(rowHeight, view.Height);
        }
    }
}