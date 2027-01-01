using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Fishing.Core
{
    /// <summary>
    /// Asks the home's router (by UPnP) to let friends in through one port, and what the home's address on the internet is.
    /// Only used when the host asks for it, and closed again when the lake closes.
    /// </summary>
    public sealed class Router
    {
        readonly string control, service; readonly IPAddress here; int open;

        Router(string control, string service, IPAddress here) { this.control = control; this.service = service; this.here = here; }

        /// <summary>Looks for a router that takes requests. Takes up to about five seconds; not for the main thread. Null if there is none.</summary>
        public static Router Find()
        {
            var here = Party.HomeAddress(); if (IPAddress.IsLoopback(here)) return null;
            try
            {
                using var u = new UdpClient(new IPEndPoint(here, 0)); u.Client.ReceiveTimeout = 2500;
                foreach (var kind in new[] { "urn:schemas-upnp-org:device:InternetGatewayDevice:1", "urn:schemas-upnp-org:device:InternetGatewayDevice:2" }) { var q = Encoding.ASCII.GetBytes($"M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 2\r\nST: {kind}\r\n\r\n"); u.Send(q, q.Length, "239.255.255.250", 1900); }
                for (int i = 0; i < 6; i++)
                {
                    IPEndPoint from = null; string a = Encoding.ASCII.GetString(u.Receive(ref from)); var m = Regex.Match(a, @"^LOCATION:\s*(http://\S+)", RegexOptions.IgnoreCase | RegexOptions.Multiline); if (!m.Success) continue;
                    // Only the device that answered may say where it is described.
                    var at = new Uri(m.Groups[1].Value); if (at.Host != from.Address.ToString()) continue; string xml = Ask(at.ToString(), null, null);
                    var s = Regex.Match(xml, @"<serviceType>\s*(urn:schemas-upnp-org:service:WAN(?:IP|PPP)Connection:\d)\s*</serviceType>.*?<controlURL>\s*(.*?)\s*</controlURL>", RegexOptions.Singleline); if (!s.Success) continue; var c = new Uri(at, s.Groups[2].Value); if (c.Host != at.Host) continue; return new Router(c.ToString(), s.Groups[1].Value, here);
                }
            }
            catch (Exception) { }
            return null;
        }

        static string Ask(string url, string action, string body)
        {
            var q = (HttpWebRequest)WebRequest.Create(url); q.Timeout = 4000; q.ReadWriteTimeout = 4000; q.Proxy = null; q.AllowAutoRedirect = false;
            if (body != null) { q.Method = "POST"; q.ContentType = "text/xml; charset=\"utf-8\""; q.Headers["SOAPAction"] = "\"" + action + "\""; var b = Encoding.UTF8.GetBytes(body); q.ContentLength = b.Length; using var s = q.GetRequestStream(); s.Write(b, 0, b.Length); }
            using var a = q.GetResponse(); using var r = new StreamReader(a.GetResponseStream()); var part = new char[200000]; int n = r.ReadBlock(part, 0, part.Length); return new string(part, 0, n);
        }

        string Do(string what, string inside) => Ask(control, service + "#" + what, $"<?xml version=\"1.0\"?><s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\"><s:Body><u:{what} xmlns:u=\"{service}\">{inside}</u:{what}></s:Body></s:Envelope>");

        /// <summary>The home's address on the internet, or null if this router does not have one of its own.</summary>
        public IPAddress Outside()
        {
            try
            {
                var m = Regex.Match(Do("GetExternalIPAddress", ""), @"<NewExternalIPAddress>\s*([\d.]+)"); if (!m.Success || !IPAddress.TryParse(m.Groups[1].Value, out var ip)) return null; var b = ip.GetAddressBytes();
                bool shared = b[0] == 0 || b[0] == 10 || b[0] == 127 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 100 && b[1] >= 64 && b[1] < 128; return shared ? null : ip;
            }
            catch (Exception) { return null; }
        }

        public bool Open(int port)
        {
            // For eight hours at most, in case the game cannot close it again. Some routers only take "for good" (0).
            foreach (int seconds in new[] { 28800, 0 }) try { Do("AddPortMapping", $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{port}</NewExternalPort><NewProtocol>TCP</NewProtocol><NewInternalPort>{port}</NewInternalPort><NewInternalClient>{here}</NewInternalClient><NewEnabled>1</NewEnabled><NewPortMappingDescription>Cedar Hollow Fishing</NewPortMappingDescription><NewLeaseDuration>{seconds}</NewLeaseDuration>"); open = port; return true; } catch (Exception) { }
            return false;
        }

        public void Close() { if (open == 0) return; int port = open; open = 0; try { Do("DeletePortMapping", $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{port}</NewExternalPort><NewProtocol>TCP</NewProtocol>"); } catch (Exception) { } }
    }
}
