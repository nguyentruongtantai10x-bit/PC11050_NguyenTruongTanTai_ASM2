using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [SerializeField] private GameObject panelLogin;
    [SerializeField] private GameObject panelGame;
    [SerializeField] private TMP_InputField inputUsername;
    [SerializeField] private TMP_InputField inputPassword;
    [SerializeField] private Button buttonLogin;
    [SerializeField] private TMP_Text textLoginStatus;
    [SerializeField] private TMP_Text textWelcome;
    [SerializeField] private TMP_InputField inputCharacterName;
    [SerializeField] private TMP_Dropdown dropdownClass;
    [SerializeField] private Button buttonCreate;
    [SerializeField] private TMP_Dropdown dropdownCharacters;
    [SerializeField] private TMP_Text textStats;
    [SerializeField] private Button buttonLevelUp;
    [SerializeField] private TMP_Text textGameStatus;
    [SerializeField] private Button buttonLogout;
    [SerializeField] private ApiClient api;

    private readonly List<ClassDto> classes = new List<ClassDto>();
    private readonly List<CharacterDto> characters = new List<CharacterDto>();

    private void Start()
    {
        panelLogin.SetActive(true);
        panelGame.SetActive(false);
        buttonLevelUp.interactable = false;

        buttonLogin.onClick.AddListener(OnLogin);
        buttonCreate.onClick.AddListener(OnCreateCharacter);
        buttonLevelUp.onClick.AddListener(OnLevelUp);
        buttonLogout.onClick.AddListener(OnLogout);
        dropdownCharacters.onValueChanged.AddListener(OnCharacterSelected);
    }

    private void Call(string method, string path, string body, System.Action<string, long> handler)
    {
        api.Send(method, path, body, delegate (string text, long code)
        {
            if (code == 401)
            {
                ResetToLogin("Phiên đăng nhập hết hạn, hãy đăng nhập lại.");
                return;
            }
            handler(text, code);
        });
    }

    private void OnLogin()
    {
        string username = inputUsername.text.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(inputPassword.text))
        {
            textLoginStatus.text = "Nhập tên đăng nhập và mật khẩu.";
            return;
        }

        buttonLogin.interactable = false;
        textLoginStatus.text = "Đang đăng nhập…";
        LoginRequest request = new LoginRequest { username = username, password = inputPassword.text };
        api.Send("POST", "/api/auth/login", JsonUtility.ToJson(request), delegate (string text, long code)
        {
            buttonLogin.interactable = true;
            if (code == 200)
            {
                LoginResponse response = JsonUtility.FromJson<LoginResponse>(text);
                api.SetToken(response.token);
                inputPassword.text = "";
                textLoginStatus.text = "";
                panelLogin.SetActive(false);
                panelGame.SetActive(true);
                LoadData();
                return;
            }
            textLoginStatus.text = code == 401
                ? "Sai tên đăng nhập hoặc mật khẩu"
                : text;
        });
    }

    private void LoadData()
    {
        textGameStatus.text = "";
        Call("GET", "/api/accounts/me", "", delegate (string text, long code)
        {
            if (code == 200)
            {
                AccountDto account = JsonUtility.FromJson<AccountDto>(text);
                textWelcome.text = "Xin chào " + account.username + " · Số dư: " + account.balance + " Xu";
            }
        });

        Call("GET", "/api/classes", "", delegate (string text, long code)
        {
            if (code != 200) return;
            ClassList list = JsonUtility.FromJson<ClassList>(WrapArray(text));
            classes.Clear();
            classes.AddRange(list.items);
            dropdownClass.ClearOptions();
            List<string> names = new List<string>();
            foreach (ClassDto item in classes) names.Add(item.name);
            dropdownClass.AddOptions(names);
        });

        LoadCharacters(true);
    }

    private void LoadCharacters(bool selectFirst)
    {
        Call("GET", "/api/characters", "", delegate (string text, long code)
        {
            if (code != 200) return;
            CharacterList list = JsonUtility.FromJson<CharacterList>(WrapArray(text));
            characters.Clear();
            characters.AddRange(list.items);
            RebuildCharacterDropdown();
            if (characters.Count == 0)
            {
                textStats.text = "Chưa có nhân vật – hãy tạo ở khung bên trái";
                buttonLevelUp.interactable = false;
                return;
            }
            SelectCharacter(selectFirst ? 0 : Mathf.Min(dropdownCharacters.value, characters.Count - 1));
        });
    }

    private static string WrapArray(string json)
    {
        return "{\"items\":" + json + "}";
    }

    private void RebuildCharacterDropdown()
    {
        dropdownCharacters.ClearOptions();
        List<string> options = new List<string>();
        foreach (CharacterDto c in characters)
        {
            options.Add(c.name + " – " + c.className + " (Lv " + c.level + ")");
        }
        dropdownCharacters.AddOptions(options);
        dropdownCharacters.RefreshShownValue();
    }

    private void OnCharacterSelected(int index)
    {
        SelectCharacter(index);
    }

    private void SelectCharacter(int index)
    {
        if (index < 0 || index >= characters.Count) return;
        dropdownCharacters.value = index;
        ShowStats(characters[index]);
        buttonLevelUp.interactable = characters[index].level < 100;
    }

    private void ShowStats(CharacterDto c)
    {
        textStats.text = "Cấp: " + c.level + "\nHP: " + c.hp + "\nCông: " + c.attack + "\nThủ: " + c.defense;
    }

    private void OnCreateCharacter()
    {
        string name = inputCharacterName.text.Trim();
        if (name.Length < 2 || name.Length > 50)
        {
            textGameStatus.text = "Tên nhân vật phải có từ 2 đến 50 ký tự.";
            return;
        }
        if (dropdownClass.value < 0 || dropdownClass.value >= classes.Count)
        {
            textGameStatus.text = "Hãy chọn lớp cho nhân vật.";
            return;
        }

        buttonCreate.interactable = false;
        CreateCharacterRequest request = new CreateCharacterRequest
        {
            name = name,
            classId = classes[dropdownClass.value].id
        };
        Call("POST", "/api/characters", JsonUtility.ToJson(request), delegate (string text, long code)
        {
            buttonCreate.interactable = true;
            if (code == 201)
            {
                CharacterDto created = JsonUtility.FromJson<CharacterDto>(text);
                characters.Add(created);
                RebuildCharacterDropdown();
                SelectCharacter(characters.Count - 1);
                inputCharacterName.text = "";
                textGameStatus.text = "Đã tạo " + created.name + " (" + created.className + ")";
                return;
            }
            textGameStatus.text = text;
        });
    }

    private void OnLevelUp()
    {
        int index = dropdownCharacters.value;
        if (index < 0 || index >= characters.Count)
        {
            textGameStatus.text = "Chưa có nhân vật để thăng cấp.";
            return;
        }

        CharacterDto current = characters[index];
        buttonLevelUp.interactable = false;
        Call("POST", "/api/characters/" + current.id + "/level-up", "{}", delegate (string text, long code)
        {
            if (code == 200)
            {
                CharacterDto updated = JsonUtility.FromJson<CharacterDto>(text);
                characters[index] = updated;
                RebuildCharacterDropdown();
                SelectCharacter(index);
                textGameStatus.text = "Lên cấp " + updated.level + " thành công";
                return;
            }
            if (code == 409)
            {
                textGameStatus.text = "Nhân vật đã đạt cấp tối đa (100)";
                buttonLevelUp.interactable = false;
                return;
            }
            if (code == 404)
            {
                textGameStatus.text = "Không tìm thấy nhân vật của bạn";
                LoadCharacters(false);
                return;
            }
            textGameStatus.text = text;
            buttonLevelUp.interactable = true;
        });
    }

    private void OnLogout()
    {
        ResetToLogin("");
    }

    private void ResetToLogin(string message)
    {
        api.ClearToken();
        classes.Clear();
        characters.Clear();
        dropdownClass.ClearOptions();
        dropdownCharacters.ClearOptions();
        textStats.text = "";
        textWelcome.text = "";
        textGameStatus.text = "";
        inputPassword.text = "";
        buttonLevelUp.interactable = false;
        panelGame.SetActive(false);
        panelLogin.SetActive(true);
        textLoginStatus.text = message;
    }
}
