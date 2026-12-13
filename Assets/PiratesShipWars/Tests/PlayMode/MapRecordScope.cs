using NUnit.Framework;
using PSW.Unity;
using UnityEngine;

namespace PSW.Tests.PlayMode
{
    [SetUpFixture]
    public sealed class MapRecordScope
    {
        private string _original;

        [OneTimeSetUp]
        public void PreserveLastMap()
        {
            _original = PlayerPrefs.HasKey(MapRecord.Key) ? PlayerPrefs.GetString(MapRecord.Key) : null;
        }

        [OneTimeTearDown]
        public void RestoreLastMap()
        {
            if (_original == null)
            {
                PlayerPrefs.DeleteKey(MapRecord.Key);
            }
            else
            {
                PlayerPrefs.SetString(MapRecord.Key, _original);
            }
        }
    }
}
