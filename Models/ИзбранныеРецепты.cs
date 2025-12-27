using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class ИзбранныеРецепты
{
    public int IdПользователя { get; set; }

    public int IdРецепта { get; set; }

    public DateTime? ДатаДобавления { get; set; }

    public virtual Пользователи IdПользователяNavigation { get; set; } = null!;

    public virtual Рецепты IdРецептаNavigation { get; set; } = null!;
}
