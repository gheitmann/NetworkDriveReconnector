using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using MediaPortal.Configuration;
using MediaPortal.GUI.Library;

namespace NetworkDriveReconnector
{
  /// <summary>
  /// MediaPortal 1.39 rebuild of the NetworkDriveReconnector process plugin (0.5, FreakyJ).
  /// Reconnects mapped network drives when MediaPortal starts via WNetAddConnection2.
  /// Configuration: %Config%\NetworkDriveReconnector.xml (edited in the plugin setup dialog).
  /// </summary>
  public class NetworkDriveReconnectorPlugin : IPlugin, ISetupForm
  {
    #region Win32

    [StructLayout(LayoutKind.Sequential)]
    private class NetResource
    {
      public int dwScope;
      public int dwType;
      public int dwDisplayType;
      public int dwUsage;
      [MarshalAs(UnmanagedType.LPWStr)] public string lpLocalName;
      [MarshalAs(UnmanagedType.LPWStr)] public string lpRemoteName;
      [MarshalAs(UnmanagedType.LPWStr)] public string lpComment;
      [MarshalAs(UnmanagedType.LPWStr)] public string lpProvider;
    }

    private const int RESOURCETYPE_DISK = 0x00000001;
    private const int CONNECT_UPDATE_PROFILE = 0x00000001;

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    private static extern int WNetAddConnection2(NetResource netResource, string password, string username, int flags);

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    private static extern int WNetGetConnection(string localName, StringBuilder remoteName, ref int length);

    #endregion

    private class DriveMap
    {
      public string Letter = "";
      public string Remote = "";
      public string User = "";
      public string Password = "";
    }

    private static string ConfigFile
    {
      get { return Config.GetFile(Config.Dir.Config, "NetworkDriveReconnector.xml"); }
    }

    private static List<DriveMap> LoadMappings()
    {
      var list = new List<DriveMap>();
      string file = ConfigFile;
      if (!File.Exists(file)) return list;
      try
      {
        var doc = new XmlDocument();
        doc.Load(file);
        XmlNodeList nodes = doc.SelectNodes("/NetworkDriveReconnector/Drive");
        if (nodes != null)
        {
          foreach (XmlNode n in nodes)
          {
            var m = new DriveMap();
            m.Letter = Attr(n, "Letter").TrimEnd(':').ToUpperInvariant();
            m.Remote = Attr(n, "Remote");
            m.User = Attr(n, "User");
            m.Password = Attr(n, "Password");
            if (m.Letter.Length == 1 && m.Remote.Length > 0) list.Add(m);
          }
        }
      }
      catch (Exception ex)
      {
        Log.Error("NetworkDriveReconnector: cannot read config {0}: {1}", file, ex.Message);
      }
      return list;
    }

    private static string Attr(XmlNode n, string name)
    {
      XmlAttribute a = n.Attributes == null ? null : n.Attributes[name];
      return a == null ? "" : a.Value;
    }

    private static void SaveMappings(List<DriveMap> list)
    {
      var doc = new XmlDocument();
      XmlElement root = doc.CreateElement("NetworkDriveReconnector");
      doc.AppendChild(root);
      foreach (DriveMap m in list)
      {
        XmlElement e = doc.CreateElement("Drive");
        e.SetAttribute("Letter", m.Letter);
        e.SetAttribute("Remote", m.Remote);
        e.SetAttribute("User", m.User);
        e.SetAttribute("Password", m.Password);
        root.AppendChild(e);
      }
      doc.Save(ConfigFile);
    }

    private static bool IsConnected(string letter)
    {
      var sb = new StringBuilder(512);
      int len = sb.Capacity;
      return WNetGetConnection(letter + ":", sb, ref len) == 0;
    }

    private static void ReconnectAll()
    {
      List<DriveMap> list = LoadMappings();
      if (list.Count == 0)
      {
        Log.Info("NetworkDriveReconnector: no drive mappings configured ({0})", ConfigFile);
        return;
      }
      foreach (DriveMap m in list)
      {
        if (IsConnected(m.Letter))
        {
          Log.Debug("NetworkDriveReconnector: drive {0}: is already connected", m.Letter);
          continue;
        }
        var nr = new NetResource();
        nr.dwType = RESOURCETYPE_DISK;
        nr.lpLocalName = m.Letter + ":";
        nr.lpRemoteName = m.Remote;
        string user = string.IsNullOrEmpty(m.User) ? null : m.User;
        string pass = string.IsNullOrEmpty(m.Password) ? null : m.Password;
        int rc = WNetAddConnection2(nr, pass, user, CONNECT_UPDATE_PROFILE);
        if (rc == 0)
          Log.Info("NetworkDriveReconnector: reconnected {0}: -> {1}", m.Letter, m.Remote);
        else
          Log.Error("NetworkDriveReconnector: reconnect {0}: -> {1} failed (error {2})", m.Letter, m.Remote, rc);
      }
    }

    #region IPlugin

    public void Start()
    {
      Log.Info("NetworkDriveReconnector: starting (MediaPortal 1.39 rebuild 0.5.999)");
      try
      {
        ReconnectAll();
      }
      catch (Exception ex)
      {
        Log.Error("NetworkDriveReconnector: {0}", ex);
      }
    }

    public void Stop()
    {
    }

    #endregion

    #region ISetupForm

    public string Author()
    {
      return "FreakyJ; MediaPortal 1.39 rebuild by gheitmann";
    }

    public string Description()
    {
      return "Reconnects mapped network drives (drive letter, UNC path, optional credentials) when MediaPortal starts. Uses WNetAddConnection2; configuration in the plugin setup.";
    }

    public bool DefaultEnabled()
    {
      return true;
    }

    public bool CanEnable()
    {
      return true;
    }

    public int GetWindowId()
    {
      return -1;
    }

    public bool HasSetup()
    {
      return true;
    }

    public string PluginName()
    {
      return "Network Drive Reconnector";
    }

    public void ShowPlugin()
    {
      using (var form = new ConfigForm())
      {
        form.ShowDialog();
      }
    }

    public bool GetHome(out string strButtonText, out string strButtonImage, out string strButtonImageFocus, out string strPictureImage)
    {
      strButtonText = string.Empty;
      strButtonImage = string.Empty;
      strButtonImageFocus = string.Empty;
      strPictureImage = string.Empty;
      return false;
    }

    #endregion

    /// <summary>Simple setup dialog: one line per mapping: LETTER=Remote;User;Password</summary>
    private class ConfigForm : Form
    {
      private readonly TextBox _box;
      private readonly Label _help;

      public ConfigForm()
      {
        Text = "Network Drive Reconnector";
        Width = 640;
        Height = 420;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;

        _help = new Label();
        _help.Left = 12; _help.Top = 10; _help.Width = 600; _help.Height = 70;
        _help.Text = "One mapping per line: LETTER=Remote;User;Password\r\n" +
                     "Example: Z=\\\\nas\\media;nas\\user;secret\r\n" +
                     "User and password are optional (empty = default Windows credentials).";
        Controls.Add(_help);

        _box = new TextBox();
        _box.Left = 12; _box.Top = 84; _box.Width = 600; _box.Height = 240;
        _box.Multiline = true;
        _box.ScrollBars = ScrollBars.Vertical;
        _box.Font = new Font("Consolas", 10f);
        _box.Text = Format(LoadMappings());
        Controls.Add(_box);

        var save = new Button();
        save.Text = "Save";
        save.Left = 12; save.Top = 336; save.Width = 100;
        save.Click += delegate
        {
          try
          {
            SaveMappings(Parse(_box.Text));
            MessageBox.Show("Saved to " + ConfigFile, "Network Drive Reconnector");
          }
          catch (Exception ex)
          {
            MessageBox.Show("Cannot save: " + ex.Message, "Network Drive Reconnector");
          }
        };
        Controls.Add(save);

        var test = new Button();
        test.Text = "Reconnect now";
        test.Left = 120; test.Top = 336; test.Width = 120;
        test.Click += delegate
        {
          try
          {
            SaveMappings(Parse(_box.Text));
            ReconnectAll();
            MessageBox.Show("Reconnect run finished - see MediaPortal.log", "Network Drive Reconnector");
          }
          catch (Exception ex)
          {
            MessageBox.Show("Error: " + ex.Message, "Network Drive Reconnector");
          }
        };
        Controls.Add(test);

        var close = new Button();
        close.Text = "Close";
        close.Left = 540; close.Top = 336; close.Width = 72;
        close.Click += delegate { Close(); };
        Controls.Add(close);
      }

      private static string Format(List<DriveMap> list)
      {
        var sb = new StringBuilder();
        foreach (DriveMap m in list)
        {
          sb.Append(m.Letter).Append("=").Append(m.Remote).Append(";")
            .Append(m.User).Append(";").Append(m.Password).Append("\r\n");
        }
        return sb.ToString();
      }

      private static List<DriveMap> Parse(string text)
      {
        var list = new List<DriveMap>();
        foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
          string line = raw.Trim();
          if (line.Length == 0 || line.StartsWith("#")) continue;
          int eq = line.IndexOf('=');
          if (eq < 1) continue;
          string letter = line.Substring(0, eq).Trim().TrimEnd(':').ToUpperInvariant();
          string rest = line.Substring(eq + 1);
          string[] parts = rest.Split(';');
          if (letter.Length != 1 || parts[0].Trim().Length == 0) continue;
          var m = new DriveMap();
          m.Letter = letter;
          m.Remote = parts[0].Trim();
          if (parts.Length > 1) m.User = parts[1].Trim();
          if (parts.Length > 2) m.Password = parts[2].Trim();
          list.Add(m);
        }
        return list;
      }
    }
  }
}
