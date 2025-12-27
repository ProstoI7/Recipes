using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class ШагиПриготовления
{
    public int IdШага { get; set; }

    public int IdРецепта { get; set; }

    public int НомерШага { get; set; }

    public string ОписаниеШага { get; set; } = null!;

    public int? Время { get; set; }

    public virtual Рецепты IdРецептаNavigation { get; set; } = null!;
}
