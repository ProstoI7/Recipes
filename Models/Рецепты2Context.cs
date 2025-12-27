using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Recipes.Models;

public partial class Рецепты2Context : DbContext
{
    public Рецепты2Context()
    {
    }

    public Рецепты2Context(DbContextOptions<Рецепты2Context> options)
        : base(options)
    {
    }

    public virtual DbSet<ИзбранныеРецепты> ИзбранныеРецептыs { get; set; }

    public virtual DbSet<Ингредиенты> Ингредиентыs { get; set; }

    public virtual DbSet<ИнгредиентыРецепта> ИнгредиентыРецептаs { get; set; }

    public virtual DbSet<Категории> Категорииs { get; set; }

    public virtual DbSet<КулинарныеКниги> КулинарныеКнигиs { get; set; }

    public virtual DbSet<Пользователи> Пользователиs { get; set; }

    public virtual DbSet<Рецепты> Рецептыs { get; set; }

    public virtual DbSet<РецептыВКнигах> РецептыВКнигахs { get; set; }

    public virtual DbSet<Теги> Тегиs { get; set; }

    public virtual DbSet<ШагиПриготовления> ШагиПриготовленияs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Data Source=.\\XZ;Initial Catalog=Рецепты2;Integrated Security=True;Trust Server Certificate=True");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("Cyrillic_General_CI_AS");

        modelBuilder.Entity<ИзбранныеРецепты>(entity =>
        {
            entity.HasKey(e => new { e.IdПользователя, e.IdРецепта }).HasName("PK__Избранны__C2E8CF6FFD671386");

            entity.ToTable("Избранные_рецепты");

            entity.Property(e => e.IdПользователя).HasColumnName("id_пользователя");
            entity.Property(e => e.IdРецепта).HasColumnName("id_рецепта");
            entity.Property(e => e.ДатаДобавления)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Дата_добавления");

            entity.HasOne(d => d.IdПользователяNavigation).WithMany(p => p.ИзбранныеРецептыs)
                .HasForeignKey(d => d.IdПользователя)
                .HasConstraintName("FK__Избранные__id_по__46B27FE2");

            entity.HasOne(d => d.IdРецептаNavigation).WithMany(p => p.ИзбранныеРецептыs)
                .HasForeignKey(d => d.IdРецепта)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Избранные__id_ре__47A6A41B");
        });

        modelBuilder.Entity<Ингредиенты>(entity =>
        {
            entity.HasKey(e => e.IdИнгредиента).HasName("PK__Ингредие__53BA254F7D4980D7");

            entity.ToTable("Ингредиенты");

            entity.HasIndex(e => e.НазваниеИнгредиента, "UQ__Ингредие__6D801B870DCA30BF").IsUnique();

            entity.Property(e => e.IdИнгредиента).HasColumnName("id_ингредиента");
            entity.Property(e => e.ЕдиницаИзмерения)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("шт")
                .HasColumnName("Единица_измерения");
            entity.Property(e => e.НазваниеИнгредиента)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("Название_ингредиента");
        });

        modelBuilder.Entity<ИнгредиентыРецепта>(entity =>
        {
            entity.HasKey(e => e.IdИнгредиентаРецепта).HasName("PK__Ингредие__585BFBACDBE4CE48");

            entity.ToTable("Ингредиенты_рецепта");

            entity.Property(e => e.IdИнгредиентаРецепта).HasColumnName("id_ингредиента_рецепта");
            entity.Property(e => e.IdИнгредиента).HasColumnName("id_ингредиента");
            entity.Property(e => e.IdРецепта).HasColumnName("id_рецепта");
            entity.Property(e => e.Количество).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.IdИнгредиентаNavigation).WithMany(p => p.ИнгредиентыРецептаs)
                .HasForeignKey(d => d.IdИнгредиента)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Ингредиен__id_ин__367C1819");

            entity.HasOne(d => d.IdРецептаNavigation).WithMany(p => p.ИнгредиентыРецептаs)
                .HasForeignKey(d => d.IdРецепта)
                .HasConstraintName("FK__Ингредиен__id_ре__3587F3E0");
        });

        modelBuilder.Entity<Категории>(entity =>
        {
            entity.HasKey(e => e.IdКатегории).HasName("PK__Категори__965D75A01AC1EA4D");

            entity.ToTable("Категории");

            entity.HasIndex(e => e.НазваниеКатегории, "UQ__Категори__4D091F1A3DA81652").IsUnique();

            entity.Property(e => e.IdКатегории).HasColumnName("id_категории");
            entity.Property(e => e.НазваниеКатегории)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("Название_категории");
            entity.Property(e => e.ОписаниеКатегории)
                .HasColumnType("text")
                .HasColumnName("Описание_категории");
        });

        modelBuilder.Entity<КулинарныеКниги>(entity =>
        {
            entity.HasKey(e => e.IdКниги).HasName("PK__Кулинарн__50179123BC2C540A");

            entity.ToTable("Кулинарные_книги");

            entity.Property(e => e.IdКниги).HasColumnName("id_книги");
            entity.Property(e => e.IdПользователя).HasColumnName("id_пользователя");
            entity.Property(e => e.ДатаСозданияКниги)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Дата_создания_книги");
            entity.Property(e => e.НазваниеКниги)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("Название_книги");
            entity.Property(e => e.ОбложкаКниги)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("Обложка_книги");
            entity.Property(e => e.ОписаниеКниги)
                .HasColumnType("text")
                .HasColumnName("Описание_книги");

            entity.HasOne(d => d.IdПользователяNavigation).WithMany(p => p.КулинарныеКнигиs)
                .HasForeignKey(d => d.IdПользователя)
                .HasConstraintName("FK__Кулинарны__id_по__3E1D39E1");
        });

        modelBuilder.Entity<Пользователи>(entity =>
        {
            entity.HasKey(e => e.IdПользователя).HasName("PK__Пользова__AF763DA796484755");

            entity.ToTable("Пользователи");

            entity.HasIndex(e => e.Логин, "UQ__Пользова__BC2217D3F6DD706D").IsUnique();

            entity.Property(e => e.IdПользователя).HasColumnName("id_пользователя");
            entity.Property(e => e.ДатаРегистрации)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Дата_регистрации");
            entity.Property(e => e.ИмяПользователя)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Имя_пользователя");
            entity.Property(e => e.Логин)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Пароль)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Роль)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasDefaultValue("Гость");
        });

        modelBuilder.Entity<Рецепты>(entity =>
        {
            entity.HasKey(e => e.IdРецепта).HasName("PK__Рецепты__D9EF2C874548F54C");

            entity.ToTable("Рецепты");

            entity.Property(e => e.IdРецепта).HasColumnName("id_рецепта");
            entity.Property(e => e.IdПользователя).HasColumnName("id_пользователя");
            entity.Property(e => e.ВремяПриготовления).HasColumnName("Время_приготовления");
            entity.Property(e => e.ДатаОбновления)
                .HasColumnType("datetime")
                .HasColumnName("Дата_обновления");
            entity.Property(e => e.ДатаСоздания)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Дата_создания");
            entity.Property(e => e.ИзображениеРецепта)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("Изображение_рецепта");
            entity.Property(e => e.КоличествоПорций).HasColumnName("Количество_порций");
            entity.Property(e => e.Название)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.Описание).HasColumnType("text");
            entity.Property(e => e.Сложность)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("средняя");

            entity.HasOne(d => d.IdПользователяNavigation).WithMany(p => p.Рецептыs)
                .HasForeignKey(d => d.IdПользователя)
                .HasConstraintName("FK__Рецепты__id_поль__282DF8C2");

            entity.HasMany(d => d.IdКатегорииs).WithMany(p => p.IdРецептаs)
                .UsingEntity<Dictionary<string, object>>(
                    "РецептыКатегории",
                    r => r.HasOne<Категории>().WithMany()
                        .HasForeignKey("IdКатегории")
                        .HasConstraintName("FK__Рецепты_К__id_ка__2EDAF651"),
                    l => l.HasOne<Рецепты>().WithMany()
                        .HasForeignKey("IdРецепта")
                        .HasConstraintName("FK__Рецепты_К__id_ре__2DE6D218"),
                    j =>
                    {
                        j.HasKey("IdРецепта", "IdКатегории").HasName("PK__Рецепты___C08AFBDDB71ED910");
                        j.ToTable("Рецепты_Категории");
                        j.IndexerProperty<int>("IdРецепта").HasColumnName("id_рецепта");
                        j.IndexerProperty<int>("IdКатегории").HasColumnName("id_категории");
                    });

            entity.HasMany(d => d.IdТегаs).WithMany(p => p.IdРецептаs)
                .UsingEntity<Dictionary<string, object>>(
                    "РецептыТеги",
                    r => r.HasOne<Теги>().WithMany()
                        .HasForeignKey("IdТега")
                        .HasConstraintName("FK__Рецепты_т__id_те__4E53A1AA"),
                    l => l.HasOne<Рецепты>().WithMany()
                        .HasForeignKey("IdРецепта")
                        .HasConstraintName("FK__Рецепты_т__id_ре__4D5F7D71"),
                    j =>
                    {
                        j.HasKey("IdРецепта", "IdТега").HasName("PK__Рецепты___8CB3E12283E97E6B");
                        j.ToTable("Рецепты_теги");
                        j.IndexerProperty<int>("IdРецепта").HasColumnName("id_рецепта");
                        j.IndexerProperty<int>("IdТега").HasColumnName("id_тега");
                    });
        });

        modelBuilder.Entity<РецептыВКнигах>(entity =>
        {
            entity.HasKey(e => new { e.IdКниги, e.IdРецепта }).HasName("PK__Рецепты___3D8963EBEB8A653B");

            entity.ToTable("Рецепты_в_книгах");

            entity.Property(e => e.IdКниги).HasColumnName("id_книги");
            entity.Property(e => e.IdРецепта).HasColumnName("id_рецепта");
            entity.Property(e => e.ДатаДобавления)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Дата_добавления");
            entity.Property(e => e.Заметка).HasColumnType("text");

            entity.HasOne(d => d.IdКнигиNavigation).WithMany(p => p.РецептыВКнигахs)
                .HasForeignKey(d => d.IdКниги)
                .HasConstraintName("FK__Рецепты_в__id_кн__41EDCAC5");

            entity.HasOne(d => d.IdРецептаNavigation).WithMany(p => p.РецептыВКнигахs)
                .HasForeignKey(d => d.IdРецепта)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Рецепты_в__id_ре__42E1EEFE");
        });

        modelBuilder.Entity<Теги>(entity =>
        {
            entity.HasKey(e => e.IdТега).HasName("PK__Теги__55CCDA544878C3D5");

            entity.ToTable("Теги");

            entity.HasIndex(e => e.НазваниеТега, "UQ__Теги__8509B841FB7F1D21").IsUnique();

            entity.Property(e => e.IdТега).HasColumnName("id_тега");
            entity.Property(e => e.НазваниеТега)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Название_тега");
        });

        modelBuilder.Entity<ШагиПриготовления>(entity =>
        {
            entity.HasKey(e => e.IdШага).HasName("PK__Шаги_при__4EC6B005217EEB13");

            entity.ToTable("Шаги_приготовления");

            entity.HasIndex(e => new { e.IdРецепта, e.НомерШага }, "UQ__Шаги_при__BDA15C51FE9000CA").IsUnique();

            entity.Property(e => e.IdШага).HasColumnName("id_шага");
            entity.Property(e => e.IdРецепта).HasColumnName("id_рецепта");
            entity.Property(e => e.НомерШага).HasColumnName("Номер_шага");
            entity.Property(e => e.ОписаниеШага)
                .HasColumnType("text")
                .HasColumnName("Описание_шага");

            entity.HasOne(d => d.IdРецептаNavigation).WithMany(p => p.ШагиПриготовленияs)
                .HasForeignKey(d => d.IdРецепта)
                .HasConstraintName("FK__Шаги_приг__id_ре__3A4CA8FD");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
