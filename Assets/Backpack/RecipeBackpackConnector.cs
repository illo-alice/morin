using UnityEngine;

public class RecipeBackpackConnector : MonoBehaviour
{
    [SerializeField] private RecipeGenerator _recipeGenerator;
    [SerializeField] private string _playerLayerName;
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer(_playerLayerName))
            return;

        var backpack = other.gameObject.GetComponentInChildren<BackpackRecipesPage>(true);
        if (backpack == null)
            return;

        backpack.SetRecipeGenerator(_recipeGenerator);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer(_playerLayerName))
            return;
        
        var backpack = other.gameObject.GetComponentInChildren<BackpackRecipesPage>(true);
        if (backpack == null)
            return;

        backpack.SetRecipeGenerator(null);
    }
}
