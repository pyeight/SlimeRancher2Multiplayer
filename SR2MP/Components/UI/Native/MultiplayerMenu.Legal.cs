using System.Diagnostics;
using System.Text;
using Il2CppInterop.Runtime.Attributes;
using Il2CppTMPro;
using Lattice.Online;
using MelonLoader.Utils;
using SR2MP.Net;
using SR2MP.Shared.Utils;
using Starlight.UI;
using Starlight.UI.Blueprints;

namespace SR2MP.Components.UI.Native;

internal sealed partial class MultiplayerMenu
{
    internal const string TabTermsFull = "Terms of Service";

    private const string DefaultSite = "https://ranchingtogether.pyeight.dev";
    private const int LineWidth = 64;
    private const float LineHeight = 36f;

    private static int legalDocument;
    private static string returnTab = TabJoin;
    private static LegalOffer? viewing;
    private static bool legalTimerRunning;

    private static float BottomRowY => TabFloor + (RowHeight / 2f) + 6f;

    private static string dataStatus = string.Empty;
    private static string dataCode = string.Empty;
    private static bool dataBusy;
    private static bool deleteArmed;

    private static void ForgetDataCode()
    {
        dataCode = string.Empty;
        dataStatus = string.Empty;
        deleteArmed = false;
    }
    private static string site = DefaultSite;

    private static string DataFile => Path.Combine(MelonEnvironment.UserDataDirectory, "SR2MP", "ranchingtogether-online-data.json");

    /// <summary>
    /// The legal documents, with a button to accept them
    /// </summary>
    [HideFromIl2Cpp]
    private UIBlueprint TermsTab()
    {
        var pending = OnlineGate.Pending;
        var offer = pending ?? viewing;

        if (offer == null || offer.Documents.Count == 0)
            return Body([Note("Could not fetch the documents (are you connected to the internet?)", RowY(2), 26f)]);

        legalDocument = Math.Clamp(legalDocument, 0, offer.Documents.Count - 1);

        var children = new List<UIBlueprint>();

        var step = HalfWidth + 12f;
        var left = -((offer.Documents.Count - 1) * step / 2f);

        for (var i = 0; i < offer.Documents.Count; i++)
        {
            var index = i;

            children.Add(Button(offer.Documents[i].Title, new Vector2(left + (i * step), RowY(0)),
                HalfWidth, () => { legalDocument = index; forgetScroll = true; Redraw(); }, i == legalDocument, 22f));
        }

        if (pending != null)
        {
            var remaining = (int)Math.Ceiling(pending.MinSeconds - (DateTime.UtcNow - OnlineGate.Shown).TotalSeconds);

            if (remaining > 0) TickCountdown();

            children.Add(Note("Join codes (automatic hosting) and the Server Browser need these - Declining keeps them off; local hosting and joining by address still work", RowY(1), 18f));

            children.Add(Button(remaining > 0 ? $"Accept ({remaining})" : "Accept", new Vector2(-HalfX, BottomRowY), HalfWidth,
                () => OnlineGate.Answer(true), false, 24f, RowHeight, remaining <= 0));
            children.Add(Button("Decline", new Vector2(HalfX, BottomRowY), HalfWidth, () => OnlineGate.Answer(false), false, 24f));
        }
        else
        {
            children.Add(Note("You are only asked to accept when you use automatic hosting (join codes) or the Server Browser - Press data to go back", RowY(1), 18f));
        }

        var rows = new List<UIBlueprint>();

        foreach (var line in Lines(offer.Documents[legalDocument].Text))
        {
            rows.Add(new TextUIBlueprintV01
            {
                Name = "Line",
                Size = new Vector2(GridRowWidth, LineHeight),
                TextContent = line,
                DisableAutoTranslation = true,
                Alignment = TextAlignmentOptions.Left,
                FontSize = 20,
                Color = UIColor.TextGeneral,
                Margins = new Vector4(12, 0, 0, 0)
            });
        }

        var (y, height) = GridBelow(RowY(1));

        if (pending != null)
        {
            var top = RowY(1) - (RowHeight * 0.75f);
            var bottom = BottomRowY + (RowHeight / 2f) + 10f;

            height = top - bottom;
            y = top - (height / 2f);
        }

        children.Add(new GridScrollUIBlueprintV01
        {
            Name = "Document",
            Size = new Vector2(1060, height),
            Position = new Vector2(0, y),
            CellSize = new Vector2(GridRowWidth, LineHeight),
            Spacing = new Vector2(0f, 2f),
            Constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount,
            ConstraintCount = 1,
            CornerRadius = 10,
            Children = rows
        });

        return Body(children);
    }

    private void TickCountdown()
    {
        if (legalTimerRunning) return;

        legalTimerRunning = true;

        _ = Task.Run([HideFromIl2Cpp] async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(1));

            MainThreadDispatcher.Instance.Enqueue(() =>
            {
                legalTimerRunning = false;

                var pending = OnlineGate.Pending;

                if (pending == null || !isOpen) return;

                var remaining = (int)Math.Ceiling(pending.MinSeconds - (DateTime.UtcNow - OnlineGate.Shown).TotalSeconds);

                if (!ShowAcceptCountdown(remaining)) return;

                if (remaining > 0) TickCountdown();
            });
        });
    }

    private bool ShowAcceptCountdown(int remaining)
    {
        if (!rendered) return false;

        foreach (var button in rendered.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            if (!button.name.StartsWith("Accept")) continue;

            var label = button.GetComponentInChildren<TMP_Text>(true);

            if (label) label.text = remaining > 0 ? $"Accept ({remaining})" : "Accept";

            button.interactable = remaining <= 0;

            return true;
        }

        return false;
    }

    private static List<string> Lines(string text)
    {
        var lines = new List<string>();

        foreach (var written in text.Replace("\r", string.Empty).Split('\n'))
        {
            var line = written.TrimEnd();
            var heading = false;
            var indent = string.Empty;

            if (line.Length == 0)
            {
                lines.Add(string.Empty);
                continue;
            }

            if (line.StartsWith("# "))
            {
                line = line.Substring(2).ToUpperInvariant();
                heading = true;
            }
            else if (line.StartsWith("## "))
            {
                line = line.Substring(3);
                heading = true;
            }
            else if (line.StartsWith("* "))
            {
                line = "- " + line.Substring(2);
                indent = "  ";
            }
            else if (line.StartsWith("|"))
            {
                var cells = line.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(cell => cell.Trim()).ToArray();

                if (cells.All(cell => cell.All(c => c == '-'))) continue;

                line = "- " + string.Join("  /  ", cells);
                indent = "  ";
            }

            line = line.Replace("**", string.Empty);

            foreach (var part in Wrap(line, indent))
                lines.Add(heading ? $"<b>{part}</b>" : part);
        }

        return lines;
    }

    private static IEnumerable<string> Wrap(string line, string indent)
    {
        var current = new StringBuilder();

        foreach (var word in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.Length > 0 && current.Length + 1 + word.Length > LineWidth)
            {
                yield return current.ToString();
                current.Clear().Append(indent);
            }

            if (current.Length > indent.Length) current.Append(' ');

            current.Append(word);
        }

        if (current.Length > 0) yield return current.ToString();
    }

    /// <summary>
    /// What the online service holds about this install
    /// </summary>
    [HideFromIl2Cpp]
    private UIBlueprint DataTab()
    {
        var children = new List<UIBlueprint>
        {
            Note("The online service (join codes, the server browser) keeps very little about you - see or delete it here", RowY(0), 20f),

            Button("Show my data code", new Vector2(-HalfX, RowY(1)), HalfWidth, ShowDataCode, false, 22f, RowHeight, !dataBusy),
            Button("Save my data to a file", new Vector2(HalfX, RowY(1)), HalfWidth, SaveData, false, 22f, RowHeight, !dataBusy),

            Button("Read the Terms and Privacy Policy", new Vector2(-HalfX, RowY(2)), HalfWidth, ReadDocuments, false, 22f, RowHeight, !dataBusy),
            Button("Open the website", new Vector2(HalfX, RowY(2)), HalfWidth, OpenSite, false, 22f),

            Button(deleteArmed ? "Press again to delete everything" : "Delete my online data", new Vector2(0, RowY(3)), FullWidth,
                DeleteData, deleteArmed, 22f, RowHeight, !dataBusy),

            Note(dataStatus, RowY(5), 20f, "DataStatus", fit: true)
        };

        if (dataCode.Length > 0)
        {
            children.Add(new TextUIBlueprintV01
            {
                Name = "DataCode",
                Size = new Vector2(880f, RowHeight),
                Position = new Vector2(-110f, RowY(4)),
                TextContent = $"Data code: {dataCode}   (works once, for 48 hours, at {site}/delete)",
                DisableAutoTranslation = true,
                Alignment = TextAlignmentOptions.Center,
                FontSize = 19,
                Color = UIColor.TextGeneral
            });

            children.Add(CopyButton("CopyDataCode", "Copy", new Vector2(450f, RowY(4)), 200f, () => dataCode, 22f));
        }

        children.AddRange(Switch("Share anonymous player count", RowY(6), UsageCounts.Enabled,
            () => { UsageCounts.Enabled = !UsageCounts.Enabled; Redraw(); }));

        return Body(children);
    }

    [HideFromIl2Cpp]
    private void RunData(string working, Func<Task<string>> work)
    {
        if (dataBusy) return;

        dataBusy = true;
        dataStatus = working;
        Redraw();

        _ = Task.Run(async () =>
        {
            string result;

            try
            {
                result = await work();
            }
            catch (Exception ex)
            {
                result = $"Something did not work: {ex.Message}";
            }

            MainThreadDispatcher.Instance.Enqueue(() =>
            {
                dataBusy = false;
                dataStatus = result;
                Redraw();
            });
        });
    }

    private static string NothingHeld(string error)
        => error.Length > 0 ? error : "Nothing is stored about you - you have not used the online features";

    private void ShowDataCode() => RunData("Requesting a code...", async () =>
    {
        var directory = OnlineLink.Directory;
        var made = await directory.RequestDataCode();

        MainThreadDispatcher.Instance.Enqueue(() => dataCode = made?.Code ?? string.Empty);

        return made == null ? NothingHeld(directory.LastError) : "Enter this code on the website to see or erase your data there";
    });

    private void SaveData() => RunData("Requesting the data...", async () =>
    {
        var directory = OnlineLink.Directory;
        var text = await directory.ExportMyData();

        if (text == null) return NothingHeld(directory.LastError);

        Directory.CreateDirectory(Path.GetDirectoryName(DataFile)!);
        File.WriteAllText(DataFile, text);

        return $"Saved to {DataFile}";
    });

    private void ReadDocuments() => RunData("Fetching the documents...", async () =>
    {
        var directory = OnlineLink.Directory;
        var offer = await directory.Legal();

        if (offer == null) return directory.LastError.Length > 0 ? directory.LastError : "The online service could not be reached";

        MainThreadDispatcher.Instance.Enqueue(() =>
        {
            ForgetDataCode();
            viewing = offer;
            site = offer.Site.Length > 0 ? offer.Site : DefaultSite;
            legalDocument = 0;
            settingsPage = DataPage;
            readingDocuments = true;
            OpenOn(TabSettings);
        });

        return string.Empty;
    });

    private static void OpenSite()
    {
        try
        {
            Process.Start(new ProcessStartInfo(site + "/") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not open the website: {ex.Message}");
        }
    }

    private void DeleteData()
    {
        if (!deleteArmed)
        {
            deleteArmed = true;
            dataStatus = Main.Server.IsRunning
                ? "This removes everything about you and takes this world offline"
                : "This removes your installation, your acceptance and your sessions from the service - you will have to accept again to use the online features";
            Redraw();

            _ = Task.Run([HideFromIl2Cpp] async () =>
            {
                await Task.Delay(8000);

                MainThreadDispatcher.Instance.Enqueue(() =>
                {
                    if (!deleteArmed) return;

                    deleteArmed = false;
                    dataStatus = string.Empty;
                    Redraw();
                });
            });

            return;
        }

        deleteArmed = false;

        RunData("Deleting...", async () =>
        {
            var directory = OnlineLink.Directory;
            var done = await directory.DeleteMyData();

            if (!done) return directory.LastError.Length > 0 ? directory.LastError : "The service could not be reached. Nothing was deleted.";

            MainThreadDispatcher.Instance.Enqueue(() =>
            {
                dataCode = string.Empty;
                browserSessions = Array.Empty<OnlineSession>();
                browserStatus = "Press refresh to browse listed worlds";
                Main.Server.CheckInNow();
            });

            return "Data deleted - Nothing about you is left on the service or on this computer";
        });
    }
}