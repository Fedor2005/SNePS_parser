using System.Text.RegularExpressions;
using ConceptReasoningSystem;

namespace SnepsParser
{
    public class ParseErrorException : Exception
    {
        public int LineNumber { get; }
        public int Position { get; }
        public ParseErrorException(string message, int lineNumber, int position = -1)
            : base(message)
        {
            LineNumber = lineNumber;
            Position = position;
        }
    }

    class SnepsParser
    {
        private Dictionary<string, Concept> _concepts = new Dictionary<string, Concept>();
        private Dictionary<string, Relation> _relations = new Dictionary<string, Relation>();
        private Dictionary<string, ConceptInstance> _instances = new Dictionary<string, ConceptInstance>();
        private List<RelationInstance> _relationInstances = new List<RelationInstance>();
        private PossibleWorld _world = new PossibleWorld("default");

        private Concept GetOrCreateConcept(string name)
        {
            if (!_concepts.ContainsKey(name))
                _concepts[name] = new Concept(name);
            return _concepts[name];
        }

        private Relation GetOrCreateRelation(string name, Concept domain = null, Concept range = null)
        {
            if (!_relations.ContainsKey(name))
                _relations[name] = new Relation(name, domain ?? GetOrCreateConcept("Entity"), range ?? GetOrCreateConcept("Entity"));
            return _relations[name];
        }

        private ConceptInstance GetOrCreateInstance(string name, Concept type)
        {
            if (!_instances.ContainsKey(name))
            {
                var inst = new ConceptInstance(name, type);
                _instances[name] = inst;
                _world.AddInstance(inst);
            }
            return _instances[name];
        }

        // Токенизация с проверкой недопустимых символов
        private List<string> Tokenize(string line, int lineNumber)
        {
            var tokens = new List<string>();
            var regex = new Regex(@"\(|\)|[^\s()]+");
            var matches = regex.Matches(line);
            for (int i = 0; i < matches.Count; i++)
            {
                string token = matches[i].Value;
                // Проверяем недопустимые символы (например, управляющие)
                if (token.Any(ch => char.IsControl(ch) && ch != '\t'))
                    throw new ParseErrorException($"Недопустимый управляющий символ в токене '{token}'", lineNumber, matches[i].Index);
                tokens.Add(token);
            }
            return tokens;
        }

        // Парсинг S-выражения с указанием позиции
        private object ParseExpression(List<string> tokens, ref int pos, int lineNumber)
        {
            if (pos >= tokens.Count)
                throw new ParseErrorException("Неожиданный конец выражения (не хватает закрывающей скобки)", lineNumber, tokens.Count > 0 ? tokens.Count - 1 : 0);

            string token = tokens[pos++];
            if (token == "(")
            {
                var list = new List<object>();
                while (pos < tokens.Count && tokens[pos] != ")")
                {
                    try
                    {
                        list.Add(ParseExpression(tokens, ref pos, lineNumber));
                    }
                    catch (ParseErrorException ex)
                    {
                        // Перебрасываем с тем же номером строки
                        throw new ParseErrorException(ex.Message, lineNumber, ex.Position);
                    }
                }
                if (pos >= tokens.Count || tokens[pos] != ")")
                    throw new ParseErrorException("Ожидалась закрывающая скобка ')'", lineNumber, pos);
                pos++;
                return list;
            }
            else if (token == ")")
            {
                throw new ParseErrorException("Неожиданная закрывающая скобка ')'", lineNumber, pos - 1);
            }
            else
            {
                // Проверка на корректность идентификатора (допустимы буквы, цифры, дефис, вопросительный знак)
                if (!Regex.IsMatch(token, @"^[a-zA-Zа-яА-Я0-9\-\?:]+$"))
                    throw new ParseErrorException($"Недопустимый символ в имени '{token}'", lineNumber, pos - 1);
                return token;
            }
        }

        private List<object> ParseLine(string line, int lineNumber)
        {
            var tokens = Tokenize(line, lineNumber);
            if (tokens.Count == 0) return null;
            // Проверка баланса скобок
            int balance = 0;
            foreach (var t in tokens)
            {
                if (t == "(") balance++;
                else if (t == ")") balance--;
            }
            if (balance != 0)
                throw new ParseErrorException($"Несбалансированные скобки (баланс = {balance})", lineNumber);
            int pos = 0;
            var expr = ParseExpression(tokens, ref pos, lineNumber) as List<object>;
            if (pos != tokens.Count)
                throw new ParseErrorException($"Лишние токены после разбора: {string.Join(" ", tokens.Skip(pos))}", lineNumber);
            return expr;
        }

        public void ExecuteCommand(string line, int lineNumber)
        {
            line = line.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith(";;")) return;

            List<object> expr;
            try
            {
                expr = ParseLine(line, lineNumber);
            }
            catch (ParseErrorException ex)
            {
                Console.WriteLine($"Синтаксическая ошибка в строке {ex.LineNumber}: {ex.Message}");
                return;
            }

            if (expr == null || expr.Count == 0) return;
            string command = expr[0] as string;
            if (string.IsNullOrEmpty(command))
            {
                Console.WriteLine($"Ошибка в строке {lineNumber}: первый элемент не является строкой");
                return;
            }

            try
            {
                switch (command)
                {
                    case "define-frame":
                        HandleDefineFrame(expr, lineNumber);
                        break;
                    case "define-relation":
                        HandleDefineRelation(expr, lineNumber);
                        break;
                    case "assert":
                        HandleAssert(expr, lineNumber);
                        break;
                    case "ask":
                        HandleAsk(expr, lineNumber);
                        break;
                    default:
                        // Если не команда, считаем, что это факт без assert (по SNePSLOG)
                        HandleAssert(expr, lineNumber);
                        break;
                }
            }
            catch (ParseErrorException ex)
            {
                Console.WriteLine($"Ошибка в строке {lineNumber}: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Необработанная ошибка в строке {lineNumber}: {ex.Message}");
            }
        }

        private void HandleDefineFrame(List<object> expr, int lineNumber)
        {
            if (expr.Count < 2)
                throw new ParseErrorException("define-frame: недостаточно аргументов. Ожидается: (define-frame <name> [:is-a <parent>])", lineNumber);
            string name = expr[1] as string;
            if (string.IsNullOrEmpty(name))
                throw new ParseErrorException("define-frame: имя концепта должно быть строкой", lineNumber);
            Concept concept = GetOrCreateConcept(name);
            // Ищем :is-a
            for (int i = 2; i < expr.Count; i++)
            {
                if (expr[i] as string == ":is-a")
                {
                    if (i + 1 >= expr.Count)
                        throw new ParseErrorException("define-frame: после :is-a должно быть имя родителя", lineNumber);
                    string parentName = expr[i + 1] as string;
                    if (string.IsNullOrEmpty(parentName))
                        throw new ParseErrorException("define-frame: имя родителя должно быть строкой", lineNumber);
                    Concept parent = GetOrCreateConcept(parentName);
                    concept.AddParent(parent);
                    break;
                }
                else if (expr[i] is string s && !string.IsNullOrEmpty(s))
                {
                    // Игнорируем другие атрибуты, но можно предупредить
                    // Console.WriteLine($"Предупреждение: неизвестный аргумент '{s}' в define-frame");
                }
            }
        }

        private void HandleDefineRelation(List<object> expr, int lineNumber)
        {
            if (expr.Count < 2)
                throw new ParseErrorException("define-relation: недостаточно аргументов. Ожидается: (define-relation <name> [:is-a <parent>])", lineNumber);
            string name = expr[1] as string;
            if (string.IsNullOrEmpty(name))
                throw new ParseErrorException("define-relation: имя отношения должно быть строкой", lineNumber);
            Relation rel = GetOrCreateRelation(name);
            for (int i = 2; i < expr.Count; i++)
            {
                if (expr[i] as string == ":is-a")
                {
                    if (i + 1 >= expr.Count)
                        throw new ParseErrorException("define-relation: после :is-a должно быть имя родительского отношения", lineNumber);
                    string parentName = expr[i + 1] as string;
                    if (string.IsNullOrEmpty(parentName))
                        throw new ParseErrorException("define-relation: имя родителя должно быть строкой", lineNumber);
                    Relation parent = GetOrCreateRelation(parentName);
                    rel.AddParent(parent);
                    break;
                }
            }
        }

        private void HandleAssert(List<object> expr, int lineNumber)
        {
            List<object> factExpr;
            if (expr[0] as string == "assert" && expr.Count > 1)
                factExpr = expr[1] as List<object>;
            else
                factExpr = expr;

            if (factExpr == null || factExpr.Count == 0)
                throw new ParseErrorException("assert: отсутствует факт", lineNumber);

            string predicate = factExpr[0] as string;
            if (string.IsNullOrEmpty(predicate))
                throw new ParseErrorException("assert: предикат должен быть строкой", lineNumber);

            if (predicate == "instance-of")
            {
                if (factExpr.Count != 3)
                    throw new ParseErrorException("instance-of: требуется ровно 2 аргумента (имя экземпляра и имя концепта)", lineNumber);
                string instanceName = factExpr[1] as string;
                string conceptName = factExpr[2] as string;
                if (string.IsNullOrEmpty(instanceName) || string.IsNullOrEmpty(conceptName))
                    throw new ParseErrorException("instance-of: имена экземпляра и концепта должны быть строками", lineNumber);
                Concept concept = GetOrCreateConcept(conceptName);
                GetOrCreateInstance(instanceName, concept);
            }
            else
            {
                // Бинарное отношение между двумя экземплярами
                if (factExpr.Count != 3)
                    throw new ParseErrorException($"Отношение '{predicate}': требуется ровно 2 аргумента (субъект и объект)", lineNumber);
                string leftName = factExpr[1] as string;
                string rightName = factExpr[2] as string;
                if (string.IsNullOrEmpty(leftName) || string.IsNullOrEmpty(rightName))
                    throw new ParseErrorException($"Отношение '{predicate}': аргументы должны быть строками", lineNumber);
                if (!_instances.ContainsKey(leftName) || !_instances.ContainsKey(rightName))
                    throw new ParseErrorException($"Неизвестные экземпляры: '{leftName}' или '{rightName}'. Сначала объявите их через instance-of.", lineNumber);
                Relation rel = GetOrCreateRelation(predicate);
                string relInstName = $"{predicate}_{leftName}_{rightName}_{_relationInstances.Count}";
                var relInst = new RelationInstance(relInstName, rel, _instances[leftName], _instances[rightName]);
                _relationInstances.Add(relInst);
                _world.AddRelationInstance(relInst);
            }
        }

        private void HandleAsk(List<object> expr, int lineNumber)
        {
            if (expr.Count < 2)
                throw new ParseErrorException("ask: требуется выражение (ask (predicate ...))", lineNumber);
            var query = expr[1] as List<object>;
            if (query == null || query.Count == 0)
                throw new ParseErrorException("ask: выражение запроса должно быть списком", lineNumber);
            string predicate = query[0] as string;
            if (string.IsNullOrEmpty(predicate))
                throw new ParseErrorException("ask: предикат запроса должен быть строкой", lineNumber);

            bool result = false;
            if (predicate == "instance-of")
            {
                if (query.Count != 3)
                    throw new ParseErrorException("instance-of: требуется 2 аргумента", lineNumber);
                string instanceName = query[1] as string;
                string conceptName = query[2] as string;
                if (string.IsNullOrEmpty(instanceName) || string.IsNullOrEmpty(conceptName))
                    throw new ParseErrorException("instance-of: имена должны быть строками", lineNumber);
                if (_instances.ContainsKey(instanceName) && _concepts.ContainsKey(conceptName))
                    result = _instances[instanceName].IsInstanceOf(_concepts[conceptName]);
                else
                    result = false;
            }
            else if (predicate == "isa")
            {
                if (query.Count != 3)
                    throw new ParseErrorException("isa: требуется 2 аргумента (sub sup)", lineNumber);
                string sub = query[1] as string;
                string sup = query[2] as string;
                if (string.IsNullOrEmpty(sub) || string.IsNullOrEmpty(sup))
                    throw new ParseErrorException("isa: аргументы должны быть строками", lineNumber);
                if (_concepts.ContainsKey(sub) && _concepts.ContainsKey(sup))
                    result = _concepts[sub].IsSubConceptOf(_concepts[sup]);
                else if (_relations.ContainsKey(sub) && _relations.ContainsKey(sup))
                    result = _relations[sub].IsSubRelationOf(_relations[sup]);
                else
                    result = false;
            }
            else
            {
                // Проверка экземпляра отношения (с учетом ISA на связях)
                if (query.Count != 3)
                    throw new ParseErrorException($"Запрос '{predicate}': требуется 2 аргумента (субъект объект)", lineNumber);
                string leftName = query[1] as string;
                string rightName = query[2] as string;
                if (string.IsNullOrEmpty(leftName) || string.IsNullOrEmpty(rightName))
                    throw new ParseErrorException($"Запрос '{predicate}': аргументы должны быть строками", lineNumber);
                if (!_instances.ContainsKey(leftName) || !_instances.ContainsKey(rightName))
                {
                    result = false;
                }
                else
                {
                    foreach (var relInst in _relationInstances)
                    {
                        if (relInst.Left == _instances[leftName] && relInst.Right == _instances[rightName])
                        {
                            if (relInst.IsInstanceOf(GetOrCreateRelation(predicate)))
                            {
                                result = true;
                                break;
                            }
                        }
                    }
                }
            }
            Console.WriteLine($"Ask: {string.Join(" ", Flatten(query))} => {result}");
        }

        private List<string> Flatten(List<object> list)
        {
            var res = new List<string>();
            foreach (var item in list)
            {
                if (item is string s) res.Add(s);
                else if (item is List<object> sub) res.AddRange(Flatten(sub));
                else res.Add(item?.ToString());
            }
            return res;
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Укажите путь к .sneps файлу");
                return;
            }
            string filePath = args[0];
            if (!File.Exists(filePath))
            {
                Console.WriteLine($"Файл {filePath} не найден");
                return;
            }

            string[] lines = File.ReadAllLines(filePath);
            var parser = new SnepsParser();
            for (int i = 0; i < lines.Length; i++)
            {
                parser.ExecuteCommand(lines[i], i + 1);
            }
        }
    }
}