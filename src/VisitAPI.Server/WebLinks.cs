namespace VisitAPI.Server;

/// 编辑器窗口（EditorWindow）里的链接：哪些能交给系统浏览器、哪些算编辑器自己的页面。只是两个判断，tests\LinkProbe 单测。
static class WebLinks
{
    /// 能交给系统浏览器的：只有 http / https（file:、UNC、ms-… 这类会叫系统去开程序的一律不算）。
    public static bool Outside(string? uri) =>
        Uri.TryCreate(uri, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps);

    /// 是不是编辑器自己的地址：和 page 同协议、同主机、同端口。窗口的主框架只许走这种。
    public static bool Own(string? uri, string page) =>
        Uri.TryCreate(uri, UriKind.Absolute, out var u) && Uri.TryCreate(page, UriKind.Absolute, out var me)
        && u.Scheme == me.Scheme && u.Host == me.Host && u.Port == me.Port;
}
