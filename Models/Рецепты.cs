using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class Рецепты
{
    public int IdРецепта { get; set; }

    public int IdПользователя { get; set; }

    public string Название { get; set; } = null!;

    public string? Описание { get; set; }

    public int? ВремяПриготовления { get; set; }

    public string? Сложность { get; set; }

    public int? КоличествоПорций { get; set; }

    public string? ИзображениеРецепта { get; set; }

    public DateTime? ДатаСоздания { get; set; }

    public DateTime? ДатаОбновления { get; set; }

    public virtual Пользователи IdПользователяNavigation { get; set; } = null!;

    public virtual ICollection<ИзбранныеРецепты> ИзбранныеРецептыs { get; set; } = new List<ИзбранныеРецепты>();

    public virtual ICollection<ИнгредиентыРецепта> ИнгредиентыРецептаs { get; set; } = new List<ИнгредиентыРецепта>();

    public virtual ICollection<РецептыВКнигах> РецептыВКнигахs { get; set; } = new List<РецептыВКнигах>();

    public virtual ICollection<ШагиПриготовления> ШагиПриготовленияs { get; set; } = new List<ШагиПриготовления>();

    public virtual ICollection<Категории> IdКатегорииs { get; set; } = new List<Категории>();

    public virtual ICollection<Теги> IdТегаs { get; set; } = new List<Теги>();
}
