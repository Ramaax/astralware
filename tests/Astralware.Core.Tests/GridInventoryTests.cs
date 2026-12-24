#nullable enable

using Astralware.Core.Inventory;
using Xunit;

namespace Astralware.Core.Tests;

public class GridInventoryTests
{
    private static readonly ItemDefinition Iron = new("hierro", 1, 1, 1000);
    private static readonly ItemDefinition Copper = new("cobre", 1, 1, 1000);
    private static readonly ItemDefinition Machine = new("maquina", 3, 3, 1);
    private static readonly ItemDefinition Gun = new("arma", 2, 1, 1);
    private static readonly ItemDefinition Rock = new("roca", 3, 3, 1, ItemKind.RawMineral);

    [Fact]
    public void Tamanos_sin_mochila_y_caja_DECISIONS_021_y_022()
    {
        var storage = TestData.Load().Storage;
        var personal = GridInventory.Personal(storage);
        var cargo = GridInventory.Cargo(storage);
        var box = GridInventory.BaseBox(storage);
        Assert.Equal((8, 3), (personal.Columns, personal.Rows));
        Assert.Equal((3, 3), (cargo.Columns, cargo.Rows));
        Assert.Equal((8, 12), (box.Columns, box.Rows));
    }

    [Fact]
    public void La_carga_lleva_una_sola_roca_y_nada_mas()
    {
        var cargo = new GridInventory(3, 3, ItemKind.RawMineral);
        Assert.Equal(0, cargo.Add(Iron, 10));
        Assert.Equal(1, cargo.Add(Rock, 2));
        Assert.Equal(0, cargo.Add(Rock, 1));
    }

    [Fact]
    public void La_roca_no_entra_en_el_inventario_ni_en_las_cajas()
    {
        var cargo = new GridInventory(3, 3, ItemKind.RawMineral);
        var box = new GridInventory(8, 12);
        cargo.Add(Rock, 1);
        var id = cargo.Stacks[0].Id;
        Assert.False(cargo.Move(id, box, 0, 0));
        Assert.Equal(0, cargo.Transfer(id, box));
        Assert.Equal(0, cargo.TransferAll(box));
        Assert.Equal(1, cargo.UnitsOf("roca"));
        Assert.Empty(box.Stacks);
    }

    [Fact]
    public void Un_3x3_no_entra_en_huecos_fragmentados()
    {
        var grid = new GridInventory(8, 3);
        grid.Add(Iron, 1);
        Assert.True(grid.Move(grid.Stacks[0].Id, grid, 2, 1));
        grid.Add(Copper, 1);
        Assert.True(grid.Move(grid.Stacks[1].Id, grid, 5, 1));
        Assert.Equal(22, 24 - grid.UsedCells);
        Assert.Equal(0, grid.Add(Machine, 1));
    }

    [Fact]
    public void Agregar_completa_pilas_de_1000_y_devuelve_lo_que_entro()
    {
        var grid = new GridInventory(2, 1);
        Assert.Equal(700, grid.Add(Iron, 700));
        Assert.Equal(1300, grid.Add(Iron, 2000));
        Assert.Equal(new[] { 1000, 1000 }, grid.Stacks.Select(s => s.Units));
    }

    [Fact]
    public void Mover_rechaza_fuera_de_la_cuadricula_y_sobre_otro_item()
    {
        var grid = new GridInventory(8, 3);
        grid.Add(Machine, 1);
        grid.Add(Iron, 5);
        var machine = grid.Stacks[0].Id;
        var version = grid.Version;
        Assert.False(grid.Move(machine, grid, 6, 0));
        Assert.False(grid.Move(machine, grid, -1, 0));
        Assert.False(grid.Move(machine, grid, int.MaxValue, 0));
        Assert.False(grid.Move(machine, grid, 3, 0));
        Assert.False(grid.Move(machine, grid, 0, 0));
        Assert.False(grid.Move(999, grid, 0, 0));
        Assert.Equal(version, grid.Version);
    }

    [Fact]
    public void Un_objeto_grande_se_puede_correr_sobre_sus_propias_celdas()
    {
        var grid = new GridInventory(8, 3);
        grid.Add(Machine, 1);
        Assert.True(grid.Move(grid.Stacks[0].Id, grid, 1, 0));
        Assert.Equal(1, grid.Stacks[0].Column);
    }

    [Fact]
    public void Soltar_sobre_el_mismo_material_combina_y_deja_el_resto()
    {
        var bag = new GridInventory(8, 3);
        var box = new GridInventory(8, 12);
        bag.Add(Iron, 600);
        box.Add(Iron, 700);
        Assert.True(bag.Move(bag.Stacks[0].Id, box, 0, 0));
        Assert.Equal((300, 1000), (bag.UnitsOf("hierro"), box.UnitsOf("hierro")));
        Assert.False(bag.Move(bag.Stacks[0].Id, box, 0, 0));
    }

    [Fact]
    public void Dividir_conserva_las_unidades_y_necesita_lugar()
    {
        var grid = new GridInventory(2, 1);
        grid.Add(Iron, 101);
        var id = grid.Stacks[0].Id;
        Assert.False(grid.Split(id, 0));
        Assert.False(grid.Split(id, 101));
        Assert.True(grid.Split(id, 50));
        Assert.Equal(new[] { 51, 50 }, grid.Stacks.Select(s => s.Units));
        Assert.False(grid.Split(id, 10));
        Assert.Equal(101, grid.UnitsOf("hierro"));
    }

    [Fact]
    public void Depositar_todo_deja_lo_que_no_entra()
    {
        var bag = new GridInventory(8, 3);
        var box = new GridInventory(2, 1);
        bag.Add(Machine, 1);
        bag.Add(Iron, 1500);
        bag.Add(Copper, 10);
        Assert.Equal(1500, bag.TransferAll(box));
        Assert.Equal(1, bag.UnitsOf("maquina"));
        Assert.Equal(10, bag.UnitsOf("cobre"));
        Assert.Equal(0, bag.UnitsOf("hierro"));
    }

    [Fact]
    public void Ordenar_junta_pilas_y_pone_primero_lo_grande()
    {
        var grid = new GridInventory(8, 3);
        grid.Add(Iron, 300);
        grid.Split(grid.Stacks[0].Id, 100);
        grid.Add(Machine, 1);
        Assert.True(grid.Sort());
        Assert.Equal("maquina", grid.Stacks[0].Item.Id);
        Assert.Equal((0, 0), (grid.Stacks[0].Column, grid.Stacks[0].Row));
        Assert.Equal(300, Assert.Single(grid.Stacks, s => s.Item.Id == "hierro").Units);
    }

    [Fact]
    public void Miles_de_operaciones_al_azar_no_crean_ni_pierden_nada_ni_superponen()
    {
        var random = new Random(7);
        var items = new[] { Iron, Copper, Machine, Gun };
        var grids = new[] { new GridInventory(8, 3), new GridInventory(8, 12) };
        var expected = items.ToDictionary(i => i.Id, _ => 0);
        for (var n = 0; n < 20000; n++)
        {
            var from = grids[random.Next(2)];
            var to = grids[random.Next(2)];
            var id = from.Stacks.Count == 0 ? 0 : from.Stacks[random.Next(from.Stacks.Count)].Id;
            switch (random.Next(8))
            {
                case 0:
                    var item = items[random.Next(items.Length)];
                    expected[item.Id] += from.Add(item, random.Next(item.MaxStack * 2));
                    break;
                case 1:
                    var name = from.Find(id)?.Item.Id;
                    var removed = from.Remove(id, random.Next(800));
                    if (name != null)
                    {
                        expected[name] -= removed;
                    }

                    break;
                case 2: from.Split(id, random.Next(1000)); break;
                case 3: from.Transfer(id, to); break;
                case 4 when n % 20 == 0: from.TransferAll(to); break;
                case 5: from.Sort(); break;
                default: from.Move(id, to, random.Next(-1, 9), random.Next(-1, 13)); break;
            }

            foreach (var i in items)
            {
                Assert.Equal(expected[i.Id], grids.Sum(g => g.UnitsOf(i.Id)));
            }

            foreach (var g in grids)
            {
                var cells = g.Stacks.SelectMany(s => Enumerable.Range(0, s.Item.Columns * s.Item.Rows)
                    .Select(c => (X: s.Column + c % s.Item.Columns, Y: s.Row + c / s.Item.Columns))).ToList();
                Assert.Equal(cells.Count, cells.Distinct().Count());
                Assert.All(cells, c => Assert.True(c.X >= 0 && c.X < g.Columns && c.Y >= 0 && c.Y < g.Rows));
                Assert.All(g.Stacks, s => Assert.InRange(s.Units, 1, s.Item.MaxStack));
            }
        }
    }
}
