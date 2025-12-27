using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class ИнгредиентыРецепта
{
    public int IdИнгредиентаРецепта { get; set; }

    public int IdРецепта { get; set; }

    public int? IdИнгредиента { get; set; }

    public decimal? Количество { get; set; }

    public virtual Ингредиенты? IdИнгредиентаNavigation { get; set; }

    public virtual Рецепты IdРецептаNavigation { get; set; } = null!;
}
