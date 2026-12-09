using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Holds the loaded content and the company, and drives the fixed simulation step. Everything
    /// that needs game state asks this. There is exactly one per running game, on the host.
    /// </summary>
    public sealed class GameRuntime : MonoBehaviour
    {
        public static GameRuntime Instance { get; private set; }

        public ContentDatabase Content { get; private set; }
        public ContentLoadResult LoadResult { get; private set; }
        public CompanyState Company { get; private set; }

        public float AutosaveSeconds = 120f;
        /// <summary>Switched off by tests so a test run cannot overwrite a real save.</summary>
        public bool Persistence = true;
        float _sinceSave;

        public string ContentPath => Path.Combine(Application.streamingAssetsPath, "content");
        public string SavePath => Path.Combine(Application.persistentDataPath, "Saves", "company_01.save");

        public readonly List<string> Notes = new List<string>();

        void Awake()
        {
            Instance = this;
            ReloadContent();
            Company = new CompanyState(Content, Money.FromEuro(0));
            TryLoad();
        }

        void Update()
        {
            if (Company == null) return;

            int ticks = Company.Clock.Advance(Time.unscaledDeltaTime);
            if (ticks > 0) Simulate(ticks);

            if (!Persistence) return;

            _sinceSave += Time.unscaledDeltaTime;
            if (AutosaveSeconds > 0f && _sinceSave >= AutosaveSeconds)
            {
                _sinceSave = 0f;
                SaveNow();
            }
        }

        void OnApplicationQuit()
        {
            if (Persistence && Company != null) SaveNow();
        }

        /// <summary>
        /// One fixed step of the factory. Still empty, the machines move in with M3. Whatever
        /// lands here runs on integers only, so a run at time scale 1000 ends up identical.
        /// </summary>
        void Simulate(int ticks)
        {
        }

        public void ReloadContent()
        {
            LoadResult = ContentLoader.LoadDirectory(ContentPath);
            Content = LoadResult.Database;

            foreach (var issue in LoadResult.Issues)
            {
                if (issue.Level == IssueLevel.Error) UnityEngine.Debug.LogError("[Content] " + issue);
                else UnityEngine.Debug.LogWarning("[Content] " + issue);
            }

            Note($"[Content] {Content.Woods.Count} Holzarten, {Content.Items.Count} Items, " +
                 $"{Content.Recipes.Count} Rezepte, {Content.Machines.Count} Maschinen, " +
                 $"{Content.Upgrades.Count} Upgrades, {LoadResult.Issues.Count} Hinweise");
        }

        public void SaveNow()
        {
            try
            {
                SaveSystem.Save(SavePath, SaveMapper.ToSave(Company));
                Note("[Save] geschrieben: " + SavePath);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[Save] fehlgeschlagen: " + e.Message);
            }
        }

        /// <summary>Whether there is anything to carry on with.</summary>
        public bool HasSave => File.Exists(SavePath);

        /// <summary>
        /// A new company in the same workshop. The old save is copied aside first, under a name
        /// that the rotating backups never touch, and the empty state is written at once so a
        /// crash cannot bring the old company back.
        ///
        /// The world itself is rebuilt by the bootstrap, this only deals with the numbers.
        /// </summary>
        public string StartFresh()
        {
            string kept = null;

            if (Persistence && HasSave)
            {
                try
                {
                    kept = SavePath + ".vorher";
                    File.Copy(SavePath, kept, true);
                    Note("[Save] alter Stand liegt in " + Path.GetFileName(kept));
                }
                catch (System.Exception e)
                {
                    kept = null;
                    UnityEngine.Debug.LogError("[Save] Sicherung fehlgeschlagen: " + e.Message);
                }
            }

            Company = new CompanyState(Content, Money.FromEuro(0));
            _sinceSave = 0f;

            if (Persistence) SaveNow();
            Note("[Start] Neue Firma, Kontostand " + Company.Wallet.Balance);

            return kept;
        }

        public bool TryLoad()
        {
            try
            {
                var notes = new List<string>();
                var data = SaveSystem.Load(SavePath, notes);
                if (data == null) return false;

                Company = SaveMapper.FromSave(data, Content);
                foreach (var n in notes) Note("[Save] " + n);
                Note("[Save] geladen, Kontostand " + Company.Wallet.Balance);
                return true;
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[Save] nicht lesbar: " + e.Message);
                return false;
            }
        }

        public void Note(string line)
        {
            Notes.Add(line);
            if (Notes.Count > 200) Notes.RemoveAt(0);
            UnityEngine.Debug.Log(line);
        }
    }
}
