using System;
using System.Collections.Generic;
using System.IO;
using Games.Core.Auth;
using Games.UI.Specs;
using UnityEngine;

namespace Games
{
    public sealed class FileAccountStore : IAccountStore
    {
        [Serializable]
        sealed class FileData { public List<AccountRecord> accounts = new List<AccountRecord>(); }

        readonly string path;
        FileData data;

        public FileAccountStore(string path = null)
        {
            this.path = path ?? Path.Combine(Application.persistentDataPath, AppSpec.AccountsFile);
        }

        public string FilePath => path;

        FileData Data
        {
            get
            {
                if (data != null) return data;
                try { data = File.Exists(path) ? JsonUtility.FromJson<FileData>(File.ReadAllText(path)) : null; }
                catch (Exception e) { Debug.LogWarning($"Không đọc được {path}: {e.Message}"); }
                return data ??= new FileData();
            }
        }

        public AccountRecord Find(string username) => Data.accounts.Find(a => a.username == username);

        public void Save(AccountRecord account)
        {
            int i = Data.accounts.FindIndex(a => a.username == account.username);
            if (i >= 0) Data.accounts[i] = account; else Data.accounts.Add(account);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(Data, true));
        }
    }
}
