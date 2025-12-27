using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class Пользователи
{
    public int IdПользователя { get; set; }

    public string ИмяПользователя { get; set; } = null!;

    public string Логин { get; set; } = null!;

    public string Пароль { get; set; } = null!;

    public string? Роль { get; set; }

    public DateTime? ДатаРегистрации { get; set; }

    public virtual ICollection<ИзбранныеРецепты> ИзбранныеРецептыs { get; set; } = new List<ИзбранныеРецепты>();

    public virtual ICollection<КулинарныеКниги> КулинарныеКнигиs { get; set; } = new List<КулинарныеКниги>();

    public virtual ICollection<Рецепты> Рецептыs { get; set; } = new List<Рецепты>();
}
