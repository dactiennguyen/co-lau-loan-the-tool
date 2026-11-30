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

        readonly string _path;
        FileData _data;

        public FileAccountStore(string path = null)
        {
            _path = path ?? Path.Combine(Application.persistentDataPath, AppSpec.AccountsFile);
        }

        public string FilePath => _path;

        FileData Data
        {
            get
            {
                if (_data != null) return _data;
                try { _data = File.Exists(_path) ? JsonUtility.FromJson<FileData>(File.ReadAllText(_path)) : null; }
                catch (Exception e) { Debug.LogWarning($"Không đọc được {_path}: {e.Message}"); }
                return _data ??= new FileData();
            }
        }

        public AccountRecord Find(string username) => Data.accounts.Find(a => a.username == username);

        public void Save(AccountRecord account)
        {
            int i = Data.accounts.FindIndex(a => a.username == account.username);
            if (i >= 0) Data.accounts[i] = account; else Data.accounts.Add(account);
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            File.WriteAllText(_path, JsonUtility.ToJson(Data, true));
        }
    }
}
