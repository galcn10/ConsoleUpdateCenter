using ConsoleUpdateCenter.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ConsoleUpdateCenter.Providers.Steam
{
    /// <summary>
    /// Progreso en directo de una descarga de Steam a partir de logs\content_log.txt.
    ///
    /// Steam solo escribe BytesDownloaded en el .acf al parar o terminar, y la carpeta steamapps\downloading no sirve:
    /// al empezar reserva el tamaño completo de todos los archivos. Lo que sí deja en content_log.txt es:
    ///   [hora] AppID 1665460 update started : download 0/46799128240, ...      (inicio y bytes ya descargados)
    ///   [hora] Current download rate: 867.513 Mbps                             (velocidad real, cada minuto)
    ///   [hora] AppID 1665460 App update changed : Running Update,Downloading,… (descargando o no)
    /// Bytes estimados = bytes al empezar + velocidad × tiempo descargando. Steam no descarga dos juegos a la vez,
    /// así que la velocidad general es la del juego que se está descargando.
    /// </summary>
    internal sealed class SteamContentLog
    {
        internal sealed class Live
        {
            public long Bytes;
            public double BytesPerSecond;
        }

        private const int TailBytes = 512 * 1024;

        private static readonly Regex LineRx = new Regex(@"^\[(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})\]\s+(.*)$", RegexOptions.Compiled);
        private static readonly Regex RateRx = new Regex(@"(?:Current download rate:\s*|, now\s+)([\d.]+)(?:\s*Mbps|\))", RegexOptions.Compiled);

        private readonly string path;

        public SteamContentLog(string steamPath)
        {
            path = string.IsNullOrEmpty(steamPath) ? null : Path.Combine(steamPath, "logs", "content_log.txt");
        }

        public Live Estimate(string appId)
        {
            if (path == null || string.IsNullOrEmpty(appId) || !File.Exists(path))
            {
                return null;
            }

            string text;
            try
            {
                text = ReadTail(path, TailBytes);
            }
            catch (Exception e)
            {
                Log.Debug("No se pudo leer content_log.txt: " + e.Message);
                return null;
            }

            var prefix = "AppID " + appId + " ";
            DateTime? start = null;
            long startBytes = 0;
            var events = new List<Tuple<DateTime, double?, bool?>>(); // (hora, velocidad en bytes/s, descargando)

            foreach (var raw in text.Split('\n'))
            {
                var m = LineRx.Match(raw.TrimEnd('\r'));
                if (!m.Success)
                {
                    continue;
                }

                if (!DateTime.TryParseExact(m.Groups[1].Value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var ts))
                {
                    continue;
                }

                var body = m.Groups[2].Value;
                if (body.StartsWith(prefix, StringComparison.Ordinal))
                {
                    var rest = body.Substring(prefix.Length);
                    if (rest.StartsWith("update started", StringComparison.Ordinal))
                    {
                        // Cada inicio (o reanudación) trae los bytes ya descargados: se empieza a contar de nuevo
                        var dm = Regex.Match(rest, @"download (\d+)/(\d+)");
                        start = ts;
                        startBytes = dm.Success ? long.Parse(dm.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
                        events.Clear();
                        events.Add(Tuple.Create(ts, (double?)null, (bool?)true));
                    }
                    else if (start.HasValue && rest.StartsWith("App update changed", StringComparison.Ordinal))
                    {
                        events.Add(Tuple.Create(ts, (double?)null, (bool?)(rest.IndexOf("Downloading", StringComparison.Ordinal) >= 0)));
                    }
                    else if (start.HasValue && (rest.StartsWith("update canceled", StringComparison.Ordinal)
                                                || rest.StartsWith("update finished", StringComparison.Ordinal)))
                    {
                        events.Add(Tuple.Create(ts, (double?)null, (bool?)false));
                    }

                    continue;
                }

                if (start.HasValue)
                {
                    var rm = RateRx.Match(body);
                    if (rm.Success && double.TryParse(rm.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var mbps))
                    {
                        events.Add(Tuple.Create(ts, (double?)(mbps * 1000000.0 / 8.0), (bool?)null));
                    }
                }
            }

            if (!start.HasValue)
            {
                return null;
            }

            // Integrar velocidad × tiempo mientras está descargando
            var now = DateTime.Now;
            double rate = 0, sum = 0;
            var downloading = true;
            var t = start.Value;
            DateTime lastRateAt = DateTime.MinValue;
            foreach (var e in events)
            {
                if (e.Item1 > t)
                {
                    if (downloading)
                    {
                        sum += rate * (e.Item1 - t).TotalSeconds;
                    }

                    t = e.Item1;
                }

                if (e.Item2.HasValue)
                {
                    rate = e.Item2.Value;
                    lastRateAt = e.Item1;
                }

                if (e.Item3.HasValue)
                {
                    downloading = e.Item3.Value;
                }
            }

            if (downloading && now > t)
            {
                sum += rate * (now - t).TotalSeconds;
            }

            return new Live
            {
                Bytes = startBytes + (long)sum,
                // La velocidad se escribe cada minuto: si hace mucho que no hay, no se muestra
                BytesPerSecond = downloading && (now - lastRateAt).TotalSeconds < 150 ? rate : 0
            };
        }

        private static string ReadTail(string file, int max)
        {
            using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var len = fs.Length;
                var skip = Math.Max(0, len - max);
                fs.Seek(skip, SeekOrigin.Begin);
                var buf = new byte[len - skip];
                var read = 0;
                while (read < buf.Length)
                {
                    var n = fs.Read(buf, read, buf.Length - read);
                    if (n <= 0)
                    {
                        break;
                    }

                    read += n;
                }

                var text = Encoding.UTF8.GetString(buf, 0, read);
                if (skip > 0)
                {
                    var nl = text.IndexOf('\n');
                    text = nl >= 0 ? text.Substring(nl + 1) : string.Empty;
                }

                return text;
            }
        }
    }
}
