using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public class Updater : MonoBehaviour
{
    const string Repo = "Fallen-Star-Studios/IRONFALL";

    [Serializable]
    class AssetInfo
    {
        public string name;
        public string browser_download_url;
    }

    [Serializable]
    class ReleaseInfo
    {
        public string tag_name;
        public bool draft;
        public bool prerelease;
        public AssetInfo[] assets;
    }

    Action done;
    Canvas canvas;
    Text status;
    RectTransform fill;
    float barWidth;
    bool finished;

    public static void Run(Action onDone)
    {
        var go = new GameObject("Updater");
        go.AddComponent<Updater>().Begin(onDone);
    }

    void Begin(Action onDone)
    {
        done = onDone;
        if (Application.isEditor)
        {
            Finish();
            return;
        }
        BuildUi();
        StartCoroutine(Check());
    }

    void BuildUi()
    {
        float s = Ui.Scale;
        canvas = Ui.CreateCanvas("UpdaterUi", 100);
        canvas.transform.SetParent(transform, false);
        var c = new Vector2(0.5f, 0.5f);
        Ui.MakeImage(canvas.transform, "Bg", c, Vector2.zero, Vector2.one * 6000f, new Color(0.05f, 0.06f, 0.08f, 1f), null);
        Ui.MakeLabel(canvas.transform, "Title", c, new Vector2(0f, 70f * s), new Vector2(600f, 80f) * s, "IRONFALL", Mathf.RoundToInt(56f * s), TextAnchor.MiddleCenter, Color.white);
        status = Ui.MakeLabel(canvas.transform, "Status", c, new Vector2(0f, 0f), new Vector2(700f, 40f) * s, "", Mathf.RoundToInt(22f * s), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.8f));
        barWidth = 500f * s;
        Ui.MakeImage(canvas.transform, "BarBack", c, new Vector2(0f, -50f * s), new Vector2(barWidth, 12f * s), new Color(1f, 1f, 1f, 0.15f), null);
        var f = Ui.MakeImage(canvas.transform, "BarFill", c, new Vector2(-barWidth * 0.5f, -50f * s), new Vector2(0f, 12f * s), new Color(1f, 0.75f, 0.25f, 1f), null);
        fill = f.rectTransform;
        fill.pivot = new Vector2(0f, 0.5f);
    }

    void SetProgress(float p)
    {
        if (fill != null) fill.sizeDelta = new Vector2(barWidth * Mathf.Clamp01(p), fill.sizeDelta.y);
    }

    void Finish()
    {
        if (finished) return;
        finished = true;
        if (canvas != null) Destroy(canvas.gameObject);
        if (done != null) done();
        Destroy(gameObject);
    }

    IEnumerator Fail(string message)
    {
        status.text = message;
        yield return new WaitForSeconds(2f);
        Finish();
    }

    static AssetInfo Find(ReleaseInfo rel, Func<string, bool> match)
    {
        if (rel.assets == null) return null;
        foreach (var a in rel.assets)
            if (a != null && a.name != null && match(a.name)) return a;
        return null;
    }

    static bool IsNewer(string tag)
    {
        Version remote;
        Version local;
        if (!Version.TryParse(tag.TrimStart('v', 'V'), out remote)) return false;
        if (!Version.TryParse(Application.version, out local)) return false;
        return remote > local;
    }

    IEnumerator Check()
    {
        status.text = "Checking for updates...";
        ReleaseInfo rel = null;
        using (var req = UnityWebRequest.Get("https://api.github.com/repos/" + Repo + "/releases/latest"))
        {
            req.SetRequestHeader("User-Agent", "IRONFALL-Updater");
            req.SetRequestHeader("Accept", "application/vnd.github+json");
            req.timeout = 8;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                try { rel = JsonUtility.FromJson<ReleaseInfo>(req.downloadHandler.text); }
                catch (Exception) { rel = null; }
            }
        }

        if (rel == null || string.IsNullOrEmpty(rel.tag_name) || rel.draft || rel.prerelease || !IsNewer(rel.tag_name))
        {
            Finish();
            yield break;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        yield return ApplyAndroid(rel);
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
        yield return ApplyWindows(rel);
#else
        Finish();
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    static string Sha256(string path)
    {
        using (var stream = File.OpenRead(path))
        using (var sha = SHA256.Create())
        {
            var bytes = sha.ComputeHash(stream);
            var sb = new StringBuilder();
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }

    IEnumerator ApplyWindows(ReleaseInfo rel)
    {
        var zip = Find(rel, n => n.EndsWith("-windows.zip", StringComparison.OrdinalIgnoreCase));
        if (zip == null)
        {
            Finish();
            yield break;
        }
        var sha = Find(rel, n => n.Equals(zip.name + ".sha256", StringComparison.OrdinalIgnoreCase));

        string zipPath = Path.Combine(Application.temporaryCachePath, zip.name);
        if (File.Exists(zipPath)) File.Delete(zipPath);

        status.text = "Downloading " + rel.tag_name + "...";
        bool ok;
        using (var req = new UnityWebRequest(zip.browser_download_url, UnityWebRequest.kHttpVerbGET))
        {
            req.downloadHandler = new DownloadHandlerFile(zipPath);
            req.SetRequestHeader("User-Agent", "IRONFALL-Updater");
            var op = req.SendWebRequest();
            while (!op.isDone)
            {
                SetProgress(req.downloadProgress);
                yield return null;
            }
            ok = req.result == UnityWebRequest.Result.Success;
        }
        if (!ok)
        {
            yield return Fail("Download failed, starting the current version.");
            yield break;
        }

        if (sha != null)
        {
            string expected = null;
            using (var req = UnityWebRequest.Get(sha.browser_download_url))
            {
                req.SetRequestHeader("User-Agent", "IRONFALL-Updater");
                req.timeout = 15;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                    expected = req.downloadHandler.text.Trim().Split(' ', '\n', '\r')[0].ToLowerInvariant();
            }
            if (expected == null || Sha256(zipPath) != expected)
            {
                File.Delete(zipPath);
                yield return Fail("Update check failed, starting the current version.");
                yield break;
            }
        }

        string installDir = Path.GetDirectoryName(Application.dataPath);
        string exe = Path.Combine(installDir, "IRONFALL.exe");
        int pid = Process.GetCurrentProcess().Id;
        string bat = Path.Combine(Application.temporaryCachePath, "ironfall_update.bat");
        string psZip = zipPath.Replace("'", "''");
        string psDir = installDir.Replace("'", "''");

        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine(":wait");
        sb.AppendLine("tasklist /FI \"PID eq " + pid + "\" 2>nul | find \"" + pid + "\" >nul");
        sb.AppendLine("if not errorlevel 1 (timeout /t 1 /nobreak >nul & goto wait)");
        sb.AppendLine("powershell -NoProfile -ExecutionPolicy Bypass -Command \"Expand-Archive -Force -LiteralPath '" + psZip + "' -DestinationPath '" + psDir + "'\"");
        sb.AppendLine("del \"" + zipPath + "\"");
        sb.AppendLine("start \"\" \"" + exe + "\"");
        sb.AppendLine("del \"%~f0\"");
        File.WriteAllText(bat, sb.ToString());

        status.text = "Installing " + rel.tag_name + "...";
        SetProgress(1f);
        var psi = new ProcessStartInfo("cmd.exe", "/c \"\"" + bat + "\"\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        Process.Start(psi);
        yield return new WaitForSeconds(0.5f);
        Application.Quit();
    }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
    static void QueryDownload(AndroidJavaObject dm, long id, out int state, out long got, out long total)
    {
        state = 0;
        got = 0;
        total = 0;
        using (var q = new AndroidJavaObject("android.app.DownloadManager$Query"))
        {
            q.Call<AndroidJavaObject>("setFilterById", new long[] { id });
            using (var c = dm.Call<AndroidJavaObject>("query", q))
            {
                if (c == null) return;
                if (c.Call<bool>("moveToFirst"))
                {
                    state = c.Call<int>("getInt", c.Call<int>("getColumnIndex", "status"));
                    got = c.Call<long>("getLong", c.Call<int>("getColumnIndex", "bytes_so_far"));
                    total = c.Call<long>("getLong", c.Call<int>("getColumnIndex", "total_size"));
                }
                c.Call("close");
            }
        }
    }

    IEnumerator ApplyAndroid(ReleaseInfo rel)
    {
        var apk = Find(rel, n => n.EndsWith(".apk", StringComparison.OrdinalIgnoreCase));
        if (apk == null)
        {
            Finish();
            yield break;
        }

        status.text = "Downloading " + rel.tag_name + "...";
        AndroidJavaObject activity = null;
        AndroidJavaObject dm = null;
        long id = -1;
        bool started = false;
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            dm = activity.Call<AndroidJavaObject>("getSystemService", "download");
            using (var uriClass = new AndroidJavaClass("android.net.Uri"))
            using (var uri = uriClass.CallStatic<AndroidJavaObject>("parse", apk.browser_download_url))
            using (var rq = new AndroidJavaObject("android.app.DownloadManager$Request", uri))
            {
                rq.Call<AndroidJavaObject>("setTitle", "IRONFALL " + rel.tag_name);
                rq.Call<AndroidJavaObject>("setMimeType", "application/vnd.android.package-archive");
                rq.Call<AndroidJavaObject>("setNotificationVisibility", 1);
                rq.Call<AndroidJavaObject>("setDestinationInExternalFilesDir", activity, "Download", "ironfall-update.apk");
                id = dm.Call<long>("enqueue", rq);
            }
            started = true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Update download could not start: " + e.Message);
        }

        if (!started)
        {
            Application.OpenURL(apk.browser_download_url);
            Finish();
            yield break;
        }

        int state = 0;
        while (state != 8)
        {
            long got = 0;
            long total = 0;
            try { QueryDownload(dm, id, out state, out got, out total); }
            catch (Exception) { state = 16; }
            if (total > 0) SetProgress((float)got / total);
            if (state == 16)
            {
                Application.OpenURL(apk.browser_download_url);
                yield return Fail("Download failed, opening it in your browser.");
                yield break;
            }
            if (state != 8) yield return new WaitForSeconds(0.25f);
        }

        bool launched = false;
        try
        {
            using (var uri = dm.Call<AndroidJavaObject>("getUriForDownloadedFile", id))
            using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW"))
            {
                intent.Call<AndroidJavaObject>("setDataAndType", uri, "application/vnd.android.package-archive");
                intent.Call<AndroidJavaObject>("addFlags", 1 | 268435456);
                activity.Call("startActivity", intent);
            }
            launched = true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Update install could not start: " + e.Message);
        }

        if (!launched)
        {
            Application.OpenURL(apk.browser_download_url);
            yield return Fail("Could not start the installer, opening it in your browser.");
            yield break;
        }

        status.text = "Tap Install to finish updating " + rel.tag_name;
        yield return new WaitForSeconds(6f);
        Finish();
    }
#endif
}
