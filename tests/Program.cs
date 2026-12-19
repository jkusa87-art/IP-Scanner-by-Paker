using System.Net;
using System.Net.Sockets;
using PakerIPScanner;

static void Check(bool ok, string test) { if (!ok) throw new Exception(test); Console.WriteLine("OK " + test); }
Check(Scanner.ParseRange("192.168.1.0/24", out var err).Count == 254 && err == null, "CIDR");
Check(Scanner.ParseRange("192.168.1.0/31", out err).Count == 2 && err == null, "/31");
Check(Scanner.ParseRange("192.168.1.2-4,192.168.1.4", out err).Count == 3 && err == null, "dedup");
Check(Scanner.ParseRange("10.0.0.0/8", out err).Count == 0 && err != null, "range limit");
Check(Scanner.ParseRange("192.168.001.1", out err).Count == 0 && err != null, "canonical IPv4");
Check(Scanner.ParsePorts("1-65535", out err)?.Length == 65535 && err == null, "full single-host port range");
Check(Scanner.ParsePorts("0", out err) == null && err != null, "bad port");
const string repo = "jkusa87-art/IP-Scanner-by-Paker", tag = "v0.3.6", name = "IPScanner-Windows.exe";
string url = $"https://github.com/{repo}/releases/download/{tag}/{name}", hash = new string('a',64);
Check(UpdateChecks.SafeAsset(repo, tag, name, url, 123, hash), "valid update");
Check(!UpdateChecks.SafeAsset(repo, tag, name, url, 123, null), "missing digest");
Check(!UpdateChecks.SafeAsset(repo, tag, name, url.Replace("github.com", "github.com.example.com"), 123, hash), "foreign host");
Check(!UpdateChecks.SafeAsset(repo, tag, "../a.exe", url, 123, hash), "path traversal");
Check(!UpdateChecks.TryVersion("v0.3.6-beta", out _), "pre-release rejected");
Check(!UpdateChecks.SafeRedirect(new Uri("http://release-assets.githubusercontent.com/a")), "HTTP redirect rejected");
string root = Directory.CreateTempSubdirectory("ipscanner-tests-").FullName;
try
{
    await File.WriteAllTextAsync(Path.Combine(root, "index.html"), "hello");
    await File.WriteAllTextAsync(Path.Combine(root, "secret.txt"), "secret");
    using var server = new LocalServer(root);
    using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
    var uri = new Uri(server.BaseUrl);
    using var response = await http.GetAsync(server.BaseUrl);
    Check(response.IsSuccessStatusCode && await response.Content.ReadAsStringAsync() == "hello", "loopback UI");
    Check(response.Headers.Contains("Content-Security-Policy") && response.Headers.Contains("Referrer-Policy"), "security headers");
    Check((await http.GetAsync($"http://{uri.Authority}/wrong/index.html")).StatusCode == HttpStatusCode.NotFound, "wrong token");
    Check((await http.GetAsync(server.BaseUrl + "secret.txt")).StatusCode == HttpStatusCode.NotFound, "private extension");
    var req = new HttpRequestMessage(HttpMethod.Get, server.BaseUrl); req.Headers.Host = "example.com";
    Check((await http.SendAsync(req)).StatusCode == HttpStatusCode.NotFound, "fake host");
    using var head = await http.SendAsync(new HttpRequestMessage(HttpMethod.Head, server.BaseUrl));
    Check(head.IsSuccessStatusCode && (await head.Content.ReadAsByteArrayAsync()).Length == 0, "HEAD");
    using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
    var port = ((IPEndPoint)listener.LocalEndpoint).Port;
    Check((await Scanner.ScanPortsAsync(IPAddress.Loopback, new[]{port}, 500, null, CancellationToken.None)).Contains(port), "local TCP probe");
    using var cts = new CancellationTokenSource(); cts.Cancel();
    bool cancelled = false;
    try { await Scanner.ScanPortsAsync(IPAddress.Loopback, new[]{port}, 500, null, cts.Token); } catch (OperationCanceledException) { cancelled = true; }
    Check(cancelled, "cancellation");
}
finally { Directory.Delete(root, true); }
