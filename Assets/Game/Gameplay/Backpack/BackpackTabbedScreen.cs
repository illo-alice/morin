using UnityEngine;

public class BackpackTabbedScreen : MonoBehaviour
{
    [SerializeField] private GameObject[] _pages;
    [SerializeField] private BackpackTabButton[] _tabButtons;
    [SerializeField] private int _defaultPage;

    private int _currentPage = -1;

    private void Awake()
    {
        Show(_defaultPage);
    }

    private void OnEnable()
    {
        Show(_currentPage >= 0 ? _currentPage : _defaultPage);
    }

    public void Show(int index)
    {
        if (_pages == null || _pages.Length == 0)
            return;

        index = Mathf.Clamp(index, 0, _pages.Length - 1);
        _currentPage = index;

        for (var i = 0; i < _pages.Length; i++)
        {
            if (_pages[i] != null)
                _pages[i].SetActive(i == index);
        }

        if (_tabButtons == null)
            return;

        for (var i = 0; i < _tabButtons.Length; i++)
        {
            if (_tabButtons[i] != null)
                _tabButtons[i].SetSelected(i == index);
        }
    }
}
