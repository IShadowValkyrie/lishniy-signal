#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Text.RegularExpressions;
using Signal.Room;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Core
{
    internal static class LocalizationChecks
    {
        public static IEnumerator Title(StationDirector app,Action<bool,string> check,Func<string,IEnumerator> click,Func<string,IEnumerator> capture)
        {
            yield return click("Настройки");yield return click("English");
            check(app.Preferences.Language==GameLanguage.English&&Localization.Language==GameLanguage.English,"English option did not apply");
            check(PlayerPrefs.GetInt("signal.language",-1)==1,"Language choice was not saved");
            AssertEnglishUI(app,check);yield return capture("locale-settings-en");
            yield return click("ГОТОВО  →");AssertEnglishUI(app,check);yield return capture("locale-title-en");
            yield return click("НАЧАТЬ СМЕНУ     →");
            while(app.Stage!=AppStage.Intro)yield return null;
            app.ToggleQuietPause();var beat=app.Intro.Beat;int index=app.Intro.BeatIndex;
            check(HasLabel(app,Localization.Text(beat.text)),"Intro subtitle was not translated");
            app.ShowSettings();yield return click("Русский");yield return click("English");yield return click("ГОТОВО  →");
            check(app.IsQuietPaused&&app.Intro.BeatIndex==index&&app.Intro.Beat==beat,"Language switch restarted intro or changed pause");
            AssertEnglishUI(app,check);yield return capture("locale-intro-en");
            app.ToggleQuietPause();yield return click("Пропустить вступление");
            check(app.Stage==AppStage.Room,"English intro skip did not enter the room");
            // The live radio conversation can already append its first line in the same frame.
            // Validate the complete intro prefix instead of assuming the whole log stops at 23.
            var intro=JsonUtility.FromJson<Signal.Narrative.IntroScript>(Resources.Load<TextAsset>("Settings/IntroScript").text);
            int entry=0;
            foreach(var line in intro.beats)
                if(line.kind=="line"&&!string.IsNullOrWhiteSpace(line.text))
                {
                    check(entry<app.CurrentRoom.Communications.Entries.Count&&app.CurrentRoom.Communications.Entries[entry].Text==line.text,"English intro skip lost or duplicated a transcript line");
                    entry++;
                }
            yield return click("Связь");yield return click("Журнал аудита");AssertEnglishUI(app,check);yield return capture("locale-audit-en");
            app.ReturnToTitle();while(app.Stage!=AppStage.Title||app.IsTransitioning)yield return null;
            yield return click("Настройки");yield return click("Русский");yield return click("ГОТОВО  →");
            check(app.Preferences.Language==GameLanguage.Russian&&HasLabel(app,"Три сотрудника. Четыре сигнала."),"Russian title did not restore");
        }
        public static IEnumerator Notebook(StationDirector app,Action<bool,string> check,Func<string,IEnumerator> click,Func<string,IEnumerator> capture,Func<string,Vector3,Vector3,IEnumerator> captureView)
        {
            var room=app.CurrentRoom;var journal=room.Journal;int spread=journal.CurrentPage;
            int leaves=room.Drawing.StoredLeafCount,count=room.Communications.Entries.Count;
            string first=room.Communications.Entries[0].Text;
            app.ToggleQuietPause();app.ShowSettings();yield return click("English");yield return click("ГОТОВО  →");
            check(app.IsQuietPaused&&journal.CurrentPage==spread&&room.Drawing.StoredLeafCount==leaves,"Language change lost notebook state or quiet pause");
            check(room.Communications.Entries.Count==count&&room.Communications.Entries[0].Text==first,"Translation changed stored transcript");
            foreach(var label in room.GetComponentsInChildren<TextMesh>())
                check(!Regex.IsMatch(label.text,"[А-Яа-яЁё]"),"Untranslated world label: "+label.name+" / "+label.text);
            // Hidden contents unsubscribe while closed; opening must refresh the current language.
            foreach(var drawer in room.GetComponentsInChildren<StationDrawer>())
            {
                bool open=drawer.IsOpen;drawer.Restore(true);
                foreach(var label in drawer.GetComponentsInChildren<TextMesh>())
                    check(!Regex.IsMatch(label.text,"[А-Яа-яЁё]"),"Hidden drawer label kept its previous language: "+label.text);
                drawer.Restore(open);
            }
            yield return captureView("locale-dossier-en",new Vector3(.25f,1.52f,.35f),new Vector3(.25f,1.12f,.89f));
            room.Radio.Tune(false);
            check(room.transform.Find("Instruments/Radio terminal/Screen footer").GetComponent<TextMesh>().text=="WORKING / DW · STATIC","English radio caption did not follow frequency");
            room.Radio.Tune(true);
            check(room.transform.Find("Instruments/Radio terminal/Screen footer").GetComponent<TextMesh>().text=="EMERGENCY / DW","Emergency caption did not restore in English");
            yield return captureView("locale-monitors-en",new Vector3(0,1.7f,-.3f),new Vector3(0,1.69f,1.35f));
            app.ShowSettings();yield return click("Русский");yield return click("ГОТОВО  →");
            check(app.IsQuietPaused&&journal.CurrentPage==spread&&room.Drawing.StoredLeafCount==leaves,"Russian restore changed notebook state");
            app.ToggleQuietPause();
            Debug.Log("SIGNAL LOCALIZATION PASS: saved RU/EN, title/settings/intro/audit/world/dossiers, frequency captions, quiet pause, transcript and ink preservation");
        }
        private static bool HasLabel(StationDirector app,string text)
        {return app.UI.GetComponent<UIDocument>().rootVisualElement.Query<Label>().ToList().Exists(l=>l.text==text);}
        private static void AssertEnglishUI(StationDirector app,Action<bool,string> check)
        {
            foreach(var element in app.UI.GetComponent<UIDocument>().rootVisualElement.Query<TextElement>().ToList())
                if(element.visible&&element.text!="Русский")check(!Regex.IsMatch(element.text,"[А-Яа-яЁё]"),"Untranslated UI: "+element.text);
        }
    }
}

#endif
