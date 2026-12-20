using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    public sealed class SettingsUI : MonoBehaviour
    {
        private const string PrivacyPolicyUrl = "https://sites.google.com/view/asteria-snakewords-privacy";

        [SerializeField] private Button sound;
        [SerializeField] private Button music;
        [SerializeField] private Button vibration;
        [SerializeField] private Button difficulty;
        [SerializeField] private Button walls;
        [SerializeField] private Button swipe;
        [SerializeField] private Button buttons;
        [SerializeField] private Button back;
        [SerializeField] private Button privacyPolicy;
        [SerializeField] private TMP_Text soundValue;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private TMP_Text vibrationValue;
        [SerializeField] private TMP_Text difficultyValue;
        [SerializeField] private TMP_Text wallsValue;
        [SerializeField] private Image swipeImage;
        [SerializeField] private Image buttonsImage;
        [SerializeField] private Button russianLanguage;
        [SerializeField] private Button englishLanguage;
        private Button spanishLanguage, portugueseLanguage;

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            UIFactory.Heading(transform, L10n.Tr("Настройки", "Settings"), L10n.Tr("Звук, управление и правила игры.", "Sound, controls and game rules."), font);
            sound = ToggleRow("Sound", L10n.Tr("Звук", "Sound"), .72f, .791f, font, sprite, out soundValue);
            music = ToggleRow("Music", L10n.Tr("Музыка", "Music"), .635f, .706f, font, sprite, out musicValue);
            vibration = ToggleRow("Vibration", L10n.Tr("Вибрация", "Vibration"), .55f, .621f, font, sprite, out vibrationValue);
            UIFactory.Label("ControlLabel", transform, L10n.Tr("Управление", "Controls"), .1f, .504f, .9f, .541f, 24, font, UIFactory.Muted, TextAlignmentOptions.Left);
            buttons = UIFactory.Button("Buttons", transform, L10n.Tr("Стрелки", "Arrows"), .1f, .435f, .49f, .495f, font, sprite, UIFactory.Cyan, 34, true);
            swipe = UIFactory.Button("Swipe", transform, L10n.Tr("Свайп", "Swipe"), .51f, .435f, .9f, .495f, font, sprite, UIFactory.PanelColor, 34);
            swipeImage = swipe.GetComponent<Image>();
            buttonsImage = buttons.GetComponent<Image>();
            difficulty = ToggleRow("Difficulty", L10n.Tr("Сложность", "Difficulty"), .343f, .414f, font, sprite, out difficultyValue);
            walls = ToggleRow("Walls", L10n.Tr("Границы поля", "Board edges"), .258f, .329f, font, sprite, out wallsValue);
            UIFactory.Label("RuleHint", transform, L10n.Tr("Правила меняются в свободных режимах.\nВ кампании края соединены, подсказки включены.", "Rules apply to free modes.\nCampaign: wraparound edges and hints on."), .1f, .202f, .9f, .25f, 23, font, UIFactory.Muted);
            russianLanguage = UIFactory.Button("RussianLanguage", transform, "Русский", .1f, .133f, .49f, .195f, font, sprite, UIFactory.Cyan, 30, true);
            englishLanguage = UIFactory.Button("EnglishLanguage", transform, "English", .51f, .133f, .9f, .195f, font, sprite, UIFactory.PanelColor, 30);
            back = UIFactory.Button("Back", transform, L10n.Tr("<  Назад", "<  Back"), .13f, .052f, .87f, .115f, font, sprite, UIFactory.PanelColor, 37);
            ApplyVisualStyle();
        }

        private Button ToggleRow(string name, string caption, float bottom, float top, TMP_FontAsset font, Sprite sprite, out TMP_Text value)
        {
            var button = UIFactory.Button(name, transform, string.Empty, .1f, bottom, .9f, top, font, sprite, UIFactory.PanelColor);
            UIFactory.Label("Label", button.transform, caption, .055f, .16f, .60f, .84f, 36, font, UIFactory.White, TextAlignmentOptions.Left);
            value = UIFactory.Label("Value", button.transform, L10n.Tr("Вкл", "On"), .60f, .16f, .94f, .84f, 29, font, UIFactory.Cyan, TextAlignmentOptions.Right);
            return button;
        }

        public void Initialize(GameUI ui, GameManager game)
        {
            ApplyVisualStyle();
            sound.onClick.AddListener(() => { game.PlayButtonClick(); game.Settings.soundEnabled = !game.Settings.soundEnabled; game.UpdateSettings(); Refresh(game); });
            music.onClick.AddListener(() => { game.PlayButtonClick(); game.Settings.musicEnabled = !game.Settings.musicEnabled; game.UpdateSettings(); Refresh(game); });
            vibration.onClick.AddListener(() => { game.PlayButtonClick(); game.Settings.vibrationEnabled = !game.Settings.vibrationEnabled; game.UpdateSettings(); Refresh(game); });
            difficulty.onClick.AddListener(() => { game.PlayButtonClick(); game.Settings.hardDifficulty = !game.Settings.hardDifficulty; game.UpdateSettings(); Refresh(game); });
            walls.onClick.AddListener(() => { game.PlayButtonClick(); game.Settings.wrapWalls = !game.Settings.wrapWalls; game.UpdateSettings(); Refresh(game); });
            swipe.onClick.AddListener(() => { game.PlayButtonClick(); game.Settings.controlType = 0; game.UpdateSettings(); Refresh(game); });
            buttons.onClick.AddListener(() => { game.PlayButtonClick(); game.Settings.controlType = 1; game.UpdateSettings(); Refresh(game); });
            spanishLanguage = UIFactory.Button("SpanishLanguage",transform,"Español",.51f,.111f,.705f,.181f,soundValue.font,back.image.sprite,UIFactory.PanelColor,32);
            portugueseLanguage = UIFactory.Button("PortugueseLanguage",transform,"Português",.72f,.111f,.92f,.181f,soundValue.font,back.image.sprite,UIFactory.PanelColor,32);
            var choices=new[]{russianLanguage,englishLanguage,spanishLanguage,portugueseLanguage};
            for(int i=0;i<choices.Length;i++){
                UIFactory.SetBounds(choices[i].transform,.055f+i*.226f,.111f,.269f+i*.226f,.181f);
                UIFactory.SetFontRange(choices[i].GetComponentInChildren<TMP_Text>(),20,34);
            }
            spanishLanguage.onClick.AddListener(()=>{game.PlayButtonClick();L10n.SetLanguage(GameLanguage.Spanish);Refresh(game);});
            portugueseLanguage.onClick.AddListener(()=>{game.PlayButtonClick();L10n.SetLanguage(GameLanguage.Portuguese);Refresh(game);});
            russianLanguage.onClick.AddListener(() => { game.PlayButtonClick(); L10n.SetLanguage(GameLanguage.Russian); Refresh(game); });
            englishLanguage.onClick.AddListener(() => { game.PlayButtonClick(); L10n.SetLanguage(GameLanguage.English); Refresh(game); });
            privacyPolicy.onClick.AddListener(() => { game.PlayButtonClick(); Application.OpenURL(PrivacyPolicyUrl); });
            back.onClick.AddListener(ui.CloseLocalScreen);
        }

        private void ApplyVisualStyle()
        {
            UIFactory.PolishScreenHeader(transform);
            transform.Find("Subtitle").gameObject.SetActive(false);
            transform.Find("ScreenAccent").gameObject.SetActive(false);
            Section("ControlLabel", L10n.Tr("Управление", "Controls"), .847f);
            UIFactory.SetBounds(buttons.transform, .08f, .772f, .49f, .842f);
            UIFactory.SetBounds(swipe.transform, .51f, .772f, .92f, .842f);

            Section("RulesLabel", L10n.Tr("Правила игры", "Game rules"), .718f);
            UIFactory.SetBounds(difficulty.transform, .08f, .646f, .92f, .713f);
            UIFactory.SetBounds(walls.transform, .08f, .571f, .92f, .638f);
            var ruleHint = transform.Find("RuleHint").GetComponent<TMP_Text>();
            UIFactory.SetBounds(ruleHint.transform, .08f, .504f, .92f, .563f);
            ruleHint.alignment = TextAlignmentOptions.Left;
            UIFactory.SetFontRange(ruleHint, 29, 34);

            Section("AudioLabel", L10n.Tr("Звук и вибрация", "Audio and vibration"), .462f);
            UIFactory.SetBounds(sound.transform, .08f, .390f, .92f, .457f);
            UIFactory.SetBounds(music.transform, .08f, .315f, .92f, .382f);
            UIFactory.SetBounds(vibration.transform, .08f, .240f, .92f, .307f);

            Section("LanguageLabel", L10n.Tr("Язык", "Language"), .186f);
            UIFactory.SetBounds(russianLanguage.transform, .08f, .111f, .49f, .181f);
            UIFactory.SetBounds(englishLanguage.transform, .51f, .111f, .92f, .181f);
            UIFactory.SetBounds(back.transform, .08f, .020f, .34f, .090f);
            if (!privacyPolicy)
                privacyPolicy = UIFactory.Button("PrivacyPolicy", transform, L10n.Tr("Политика конфиденциальности", "Privacy policy"),
                    .36f, .020f, .92f, .090f, soundValue.font, back.image.sprite, UIFactory.PanelColor, 32);
            foreach (var row in new[] { sound, music, vibration, difficulty, walls })
            {
                row.GetComponent<Image>().color = UIFactory.PanelColor;
                var label = row.transform.Find("Label").GetComponent<TMP_Text>();
                label.fontSize = label.fontSizeMax = 40;
                label.fontSizeMin = 32;
                var value = row.transform.Find("Value").GetComponent<TMP_Text>();
                UIFactory.SetFontRange(value, 32, 39);
                value.fontStyle = FontStyles.Bold;
                var rim = row.transform.Find("TopRim");
                if (rim) rim.gameObject.SetActive(false);
            }
            foreach (var button in new[] { buttons, swipe, russianLanguage, englishLanguage, back })
            {
                var caption = button.GetComponentInChildren<TMP_Text>();
                caption.fontSize = caption.fontSizeMax = 38;
                caption.fontSizeMin = 30;
                var rim = button.transform.Find("TopRim");
                if (rim) rim.gameObject.SetActive(false);
            }
        }

        private void Section(string name, string title, float bottom)
        {
            var existing = transform.Find(name);
            var label = existing ? existing.GetComponent<TMP_Text>() :
                UIFactory.Label(name, transform, title, 0, 0, 1, 1, 34, soundValue.font, UIFactory.Muted);
            UIFactory.SetBounds(label.transform, .08f, bottom, .92f, bottom + .032f);
            label.alignment = TextAlignmentOptions.Left;
            label.fontStyle = FontStyles.Bold;
            UIFactory.SetFontRange(label, 30, 35);
        }

        public void Refresh(GameManager game)
        {
            buttons.GetComponentInChildren<TMP_Text>().text = L10n.Tr("Стрелки", "Arrows");
            privacyPolicy.GetComponentInChildren<TMP_Text>().text = L10n.Tr("Политика конфиденциальности", "Privacy policy");
            SetValue(soundValue, game.Settings.soundEnabled);
            SetValue(musicValue, game.Settings.musicEnabled);
            SetValue(vibrationValue, game.Settings.vibrationEnabled);
            difficultyValue.text = game.Settings.hardDifficulty ? L10n.Tr("Сложная", "Hard") : L10n.Tr("Лёгкая", "Easy");
            difficultyValue.color = game.Settings.hardDifficulty ? UIFactory.Purple : UIFactory.Cyan;
            wallsValue.text = game.Settings.wrapWalls ? L10n.Tr("Переход", "Wrap") : L10n.Tr("Стены", "Walls");
            wallsValue.color = UIFactory.Cyan;
            bool useSwipe = game.Settings.controlType == 0;
            SetChoice(swipe, swipeImage, useSwipe);
            SetChoice(buttons, buttonsImage, !useSwipe);
            SetChoice(russianLanguage, russianLanguage.image, L10n.Language==GameLanguage.Russian);
            if(spanishLanguage)SetChoice(spanishLanguage,spanishLanguage.image,L10n.Language==GameLanguage.Spanish);
            if(portugueseLanguage)SetChoice(portugueseLanguage,portugueseLanguage.image,L10n.Language==GameLanguage.Portuguese);
            SetChoice(englishLanguage, englishLanguage.image, L10n.IsEnglish);
        }

        private static void SetChoice(Button button, Image face, bool selected)
        {
            var caption = button.GetComponentInChildren<TMP_Text>();
            face.color = selected ? UIFactory.Cyan : UIFactory.PanelColor;
            caption.color = selected ? UIFactory.Background : UIFactory.White;
            caption.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
        }

        private void SetValue(TMP_Text label, bool value)
        {
            label.text = value ? L10n.Tr("Вкл", "On") : L10n.Tr("Выкл", "Off");
            label.color = value ? UIFactory.Cyan : UIFactory.Muted;
        }
    }
}
