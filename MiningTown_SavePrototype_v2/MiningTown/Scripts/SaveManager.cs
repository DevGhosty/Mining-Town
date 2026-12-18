using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MiningTown
{
    [DisallowMultipleComponent]
    public sealed class SaveManager : MonoBehaviour
    {
        public SaveData State { get; private set; }
        public string Status { get; private set; }
        public bool HasUnsavedChanges { get; private set; }
        public bool HasLocalSave { get; private set; }
        public string SavePath { get { return repository.FilePath; } }
        public string ExportPath { get; private set; }
        public event Action StateChanged;
        private SaveRepository repository;

        private void Awake()
        {
            string folder = Path.Combine(Application.persistentDataPath, "MiningTownSavePrototype");
            repository = new SaveRepository(Path.Combine(folder, "save.json"), new UnitySaveJsonCodec());
            ExportPath = Path.Combine(folder, "Exports", "MiningTownExport.json");
            State = SaveData.NewGame();
            HasLocalSave = File.Exists(SavePath) || File.Exists(repository.BackupPath);
            Status = "Talk to Nora by the old miner’s house [E]. Pick up fallen branches for 2 wood. Find residents on the map [N].";
            Debug.Log("Mining Town save file: " + SavePath);
        }

        public void Collect(int nodeId)
        {
            string message;
            if (GameRules.TryCollect(State, nodeId, out message))
            { HasUnsavedChanges = true; Notify(); }
            Status = message;
        }

        public void RepairBuilding(string buildingId)
        {
            string message;
            if (GameRules.TryRepairBuilding(State, buildingId, out message))
            { HasUnsavedChanges = true; Notify(); }
            Status = message;
        }

        public void RepairBridge()
        {
            string message;
            if (GameRules.TryRepairBridge(State, out message))
            { HasUnsavedChanges = true; Notify(); }
            Status = message;
        }

        public void ClearForestTrail()
        { string message; bool changed = ExpansionRules.TryClearTrail(State, out message); FinishAction(changed, message); }

        public void RecoverSupply(string id)
        { string message; bool changed = ExpansionRules.TryRecover(State, id, out message); FinishAction(changed, message); }

        public void InspectLandmark(string id)
        { string message; bool changed = ExpansionRules.TryInspect(State, id, out message); FinishAction(changed, message); }

        public void RestorePower()
        { string message; bool changed = ExpansionRules.TryRestorePower(State, out message); FinishAction(changed, message); }

        public void MarkChapterOneFinaleSeen()
        {
            State.chapterOneFinaleSeen = true;
            HasUnsavedChanges = true;
            Status = "Chapter One restored. You can keep exploring the valley.";
        }

        public bool ChangeTown(TownAction action)
        {
            string message;
            bool changed = TownNpcRules.TryChangeTown(action, State, out message);
            FinishAction(changed, message);
            return changed;
        }

        private void FinishAction(bool changed, string message)
        { if (changed) { HasUnsavedChanges = true; Notify(); } Status = message; }

        public bool PickCart(int prize)
        {
            bool changed = TownEconomy.TryPickCart(State, prize, out string message);
            FinishAction(changed, message);
            return changed;
        }

        public bool BankCart()
        {
            bool changed = TownEconomy.TryBank(State, out string message);
            FinishAction(changed, message);
            return changed;
        }

        public bool ResolveSpin(int roll)
        {
            bool changed = TownEconomy.TryResolveSpin(State, roll, out string message);
            FinishAction(changed, message);
            return changed;
        }

        public bool Chop(int tree)
        {
            bool changed = TownEconomy.TryChop(State, tree, out string message);
            FinishAction(changed, message);
            return changed;
        }

        public void RecordActiveTime(float seconds)
        {
            if (seconds <= 0 || !WorldLayout.Finite(seconds))
            {
                return;
            }
            State.activePlaySeconds += Math.Min(seconds, 0.1f);
            HasUnsavedChanges = true;
        }

        public void ShowMessage(string message) { Status = message; }

        public void MovePlayer(float dx, float dz)
        {
            MovePlayer(dx, dz, Array.Empty<SceneryFootprint>());
        }

        internal void MovePlayer(float dx, float dz, IReadOnlyList<SceneryFootprint> scenery)
        {
            if (GameRules.TryMove(State, dx, dz, scenery))
            {
                HasUnsavedChanges = true;
            }
        }

        public void ShowMineMessage() { Status = GameRules.MineMessage; }

        public void SaveLocal()
        {
            try
            {
                repository.Save(State);
                HasLocalSave = true;
                HasUnsavedChanges = false;
                Status = "Game saved.";
            }
            catch (Exception ex) when (SaveRepository.IsExpectedFileError(ex))
            { Status = "Save failed: " + ex.Message; Debug.LogWarning(Status); }
        }

        public void LoadLocal()
        {
            SaveData loaded;
            string message;
            if (repository.TryLoad(out loaded, out message))
            {
                State = loaded;
                HasUnsavedChanges = false;
                Notify();
            }
            Status = message;
        }

        public void ExportJson()
        {
            try
            {
                repository.Export(State, ExportPath);
                Status = "Saved game exported. Open Folder to find or copy it.";
            }
            catch (Exception ex) when (SaveRepository.IsExpectedFileError(ex))
            { Status = "Export failed: " + ex.Message; }
        }

        public void ImportJson()
        {
            try
            {
                SaveData imported = repository.Import(ExportPath);
                State = imported;
                HasUnsavedChanges = true;
                Notify();
                Status = "Saved game imported. Click Save to keep it as your local save.";
            }
            catch (Exception ex) when (SaveRepository.IsExpectedFileError(ex))
            { Status = "Import failed; current progress kept. " + ex.Message; }
        }

        public void NewSession()
        {
            State = SaveData.NewGame();
            HasUnsavedChanges = true;
            Status = "Talk to Nora by the old miner’s house [E]. Pick up fallen branches for 2 wood. Find residents on the map [N].";
            Notify();
        }

        public void OpenSaveFolder()
        {
            try
            {
                string directory = Path.GetDirectoryName(ExportPath);
                Directory.CreateDirectory(directory);
                Application.OpenURL(new Uri(directory + Path.DirectorySeparatorChar).AbsoluteUri);
                Status = "Opened the Exports folder. The main save.json is one folder above.";
            }
            catch (Exception ex) when (SaveRepository.IsExpectedFileError(ex))
            { Status = "Could not open folder: " + ex.Message; }
        }

        private void Notify()
        {
            if (StateChanged != null)
            {
                StateChanged();
            }
        }
    }
}
