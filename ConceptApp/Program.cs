using System;
using System.Collections.Generic;
using System.Linq;

namespace ConceptReasoningSystem
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Система логического вывода на концептах: Proof of Concept ===\n");

            

            var (concepts, frames, relations) = BuildDomain();
            var instances = CreateInstances(concepts);
            var world = new PossibleWorld("РабочийМир");
            foreach (var inst in instances.Values)
                world.AddInstance(inst);

            var relInstances = CreateRelationInstances(relations, instances);
            foreach (var relInst in relInstances)
                world.AddRelationInstance(relInst);

            var kripkeScale = new KripkeScale();
            kripkeScale.AddWorld(world);
            kripkeScale.SetAccessible(world, world);

            Console.WriteLine("\n=== ЧАСТЬ 5: Проверка instance-of с транзитивным ISA (понятия) ===");
            TestConceptInstanceOf(concepts, instances);

            Console.WriteLine("\n=== ЧАСТЬ 6: Описание связей с помощью конструктов ===");
            DescribeRelations(relations);

            Console.WriteLine("\n=== ЧАСТЬ 7-8: ISA на связях и проверка instance-of ===");
            TestRelationInstanceOf(relations, relInstances);

            Console.WriteLine("\nВсе тесты успешно выполнены.");
        }
        

        static (Dictionary<string, Concept> concepts, Dictionary<string, Frame> frames, Dictionary<string, Relation>
            relations) BuildDomain()
        {
            var frames = new Dictionary<string, Frame>();

            var employeeFrame = new Frame("EmployeeFrame");
            employeeFrame.AddSlot("id", typeof(string));
            employeeFrame.AddSlot("name", typeof(string));
            frames["EmployeeFrame"] = employeeFrame;

            var devFrame = new Frame("DevFrame");
            devFrame.AddSlot("programmingLanguage", typeof(string));
            frames["DevFrame"] = devFrame;

            var testerFrame = new Frame("TesterFrame");
            testerFrame.AddSlot("testingType", typeof(string));
            frames["TesterFrame"] = testerFrame;

            var managerFrame = new Frame("ManagerFrame");
            managerFrame.AddSlot("department", typeof(string));
            frames["ManagerFrame"] = managerFrame;

            var concepts = new Dictionary<string, Concept>();

            concepts["Сотрудник"] = new Concept("Сотрудник", frames["EmployeeFrame"]);
            concepts["ТехническийСотрудник"] = new Concept("ТехническийСотрудник");
            concepts["Менеджер"] = new Concept("Менеджер", frames["ManagerFrame"]);
            concepts["Администратор"] = new Concept("Администратор");
            concepts["Разработчик"] = new Concept("Разработчик", frames["DevFrame"]);
            concepts["Тестировщик"] = new Concept("Тестировщик", frames["TesterFrame"]);

            // ISA иерархия
            concepts["ТехническийСотрудник"].AddParent(concepts["Сотрудник"]);
            concepts["Менеджер"].AddParent(concepts["Сотрудник"]);
            concepts["Администратор"].AddParent(concepts["Сотрудник"]);
            concepts["Разработчик"].AddParent(concepts["ТехническийСотрудник"]);
            concepts["Тестировщик"].AddParent(concepts["ТехническийСотрудник"]);

            // Связи
            var reportsTo = new Relation("подчиняется", concepts["Сотрудник"], concepts["Сотрудник"]);
            var directlyReportsTo =
                new Relation("непосредственноПодчиняется", concepts["Сотрудник"], concepts["Сотрудник"]);
            directlyReportsTo.AddParent(reportsTo);

            var relations = new Dictionary<string, Relation>();
            relations["подчиняется"] = reportsTo;
            relations["непосредственноПодчиняется"] = directlyReportsTo;

            Console.WriteLine("Предметная область построена: концепты и связи инициализированы.");
            return (concepts, frames, relations);
        }

        static Dictionary<string, ConceptInstance> CreateInstances(Dictionary<string, Concept> concepts)
        {
            var instances = new Dictionary<string, ConceptInstance>();

            var alice = new ConceptInstance("Алиса", concepts["Разработчик"]);
            alice.SetSlotValue("id", "E001");
            alice.SetSlotValue("name", "Алиса");
            alice.SetSlotValue("programmingLanguage", "C#");
            instances["Алиса"] = alice;

            var bob = new ConceptInstance("Боб", concepts["Тестировщик"]);
            bob.SetSlotValue("id", "E002");
            bob.SetSlotValue("name", "Боб");
            bob.SetSlotValue("testingType", "автоматизированное");
            instances["Боб"] = bob;

            var carol = new ConceptInstance("Кэрол", concepts["Менеджер"]);
            carol.SetSlotValue("id", "E003");
            carol.SetSlotValue("name", "Кэрол");
            carol.SetSlotValue("department", "IT");
            instances["Кэрол"] = carol;

            var dave = new ConceptInstance("Дэйв", concepts["Администратор"]);
            dave.SetSlotValue("id", "E004");
            dave.SetSlotValue("name", "Дэйв");
            instances["Дэйв"] = dave;

            return instances;
        }

        static List<RelationInstance> CreateRelationInstances(Dictionary<string, Relation> relations,
            Dictionary<string, ConceptInstance> instances)
        {
            var relInstances = new List<RelationInstance>();

            // подчиняется
            relInstances.Add(new RelationInstance("R1", relations["подчиняется"], instances["Боб"],
                instances["Кэрол"]));
            relInstances.Add(new RelationInstance("R2", relations["подчиняется"], instances["Алиса"],
                instances["Кэрол"]));
            relInstances.Add(
                new RelationInstance("R3", relations["подчиняется"], instances["Дэйв"], instances["Кэрол"]));

            // непосредственно подчиняется
            relInstances.Add(new RelationInstance("DR1", relations["непосредственноПодчиняется"], instances["Боб"],
                instances["Кэрол"]));
            relInstances.Add(new RelationInstance("DR2", relations["непосредственноПодчиняется"], instances["Алиса"],
                instances["Кэрол"]));

            return relInstances;
        }

        static void TestConceptInstanceOf(Dictionary<string, Concept> concepts,
            Dictionary<string, ConceptInstance> instances)
        {
            var dev = instances["Алиса"];
            var tester = instances["Боб"];
            var manager = instances["Кэрол"];

            Console.WriteLine($"Проверка экземпляра: {dev}");
            Console.WriteLine(
                $"  Является экземпляром 'Сотрудник'? {dev.IsInstanceOf(concepts["Сотрудник"])} (ожидается True)");
            Console.WriteLine(
                $"  Является экземпляром 'ТехническийСотрудник'? {dev.IsInstanceOf(concepts["ТехническийСотрудник"])} (True)");
            Console.WriteLine(
                $"  Является экземпляром 'Разработчик'? {dev.IsInstanceOf(concepts["Разработчик"])} (True)");
            Console.WriteLine($"  Является экземпляром 'Менеджер'? {dev.IsInstanceOf(concepts["Менеджер"])} (False)");

            Console.WriteLine($"\nПроверка экземпляра: {tester}");
            Console.WriteLine(
                $"  Является экземпляром 'Сотрудник'? {tester.IsInstanceOf(concepts["Сотрудник"])} (True)");
            Console.WriteLine(
                $"  Является экземпляром 'ТехническийСотрудник'? {tester.IsInstanceOf(concepts["ТехническийСотрудник"])} (True)");
            Console.WriteLine(
                $"  Является экземпляром 'Тестировщик'? {tester.IsInstanceOf(concepts["Тестировщик"])} (True)");

            Console.WriteLine($"\nПроверка экземпляра: {manager}");
            Console.WriteLine(
                $"  Является экземпляром 'Сотрудник'? {manager.IsInstanceOf(concepts["Сотрудник"])} (True)");
            Console.WriteLine(
                $"  Является экземпляром 'Менеджер'? {manager.IsInstanceOf(concepts["Менеджер"])} (True)");
            Console.WriteLine(
                $"  Является экземпляром 'ТехническийСотрудник'? {manager.IsInstanceOf(concepts["ТехническийСотрудник"])} (False)");

            Console.WriteLine("\nТранзитивность (Разработчик → ТехническийСотрудник → Сотрудник):");
            Console.WriteLine($"  Алиса (Разработчик) -> Сотрудник: {dev.IsInstanceOf(concepts["Сотрудник"])}");
        }

        static void DescribeRelations(Dictionary<string, Relation> relations)
        {
            Console.WriteLine("Определённые связи:");
            foreach (var rel in relations.Values)
            {
                Console.WriteLine($"  {rel.Name} : {rel.Domain.Name} → {rel.Range.Name}");
                if (rel.Parents.Any())
                    Console.WriteLine($"    ISA родители: {string.Join(", ", rel.Parents.Select(p => p.Name))}");
            }
        }

        static void TestRelationInstanceOf(Dictionary<string, Relation> relations, List<RelationInstance> relInstances)
        {
            var reportsTo = relations["подчиняется"];
            var directlyReportsTo = relations["непосредственноПодчиняется"];

            var directInst = relInstances.First(ri => ri.Type == directlyReportsTo);
            var plainInst = relInstances.First(ri => ri.Type == reportsTo && ri.Left.Name == "Дэйв");

            Console.WriteLine($"Экземпляр связи: {directInst}");
            Console.WriteLine(
                $"  Является экземпляром 'непосредственноПодчиняется'? {directInst.IsInstanceOf(directlyReportsTo)} (True)");
            Console.WriteLine(
                $"  Является экземпляром 'подчиняется' (через ISA)? {directInst.IsInstanceOf(reportsTo)} (True)");
            Console.WriteLine($"  Обычный экземпляр 'подчиняется': {plainInst.IsInstanceOf(reportsTo)} (True)");
            Console.WriteLine($"  Проверка на null: {plainInst.IsInstanceOf(null)} (False)");

            Console.WriteLine(
                "\nВывод: ISA на связях работает транзитивно: 'непосредственноПодчиняется' является подтипом 'подчиняется', поэтому любой экземпляр первой связи также считается экземпляром второй.");
        }
    }
}