using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class РецептыВКнигах
{
    public int IdКниги { get; set; }

    public int IdРецепта { get; set; }

    public DateTime? ДатаДобавления { get; set; }

    public string? Заметка { get; set; }

    public virtual КулинарныеКниги IdКнигиNavigation { get; set; } = null!;

    public virtual Рецепты IdРецептаNavigation { get; set; } = null!;
}
