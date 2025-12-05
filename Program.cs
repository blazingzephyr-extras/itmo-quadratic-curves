using System.Globalization;

namespace QuadraticCurves;

internal class Block
{
    public string Coeff = "";
    public Dictionary<char, string> Variables = [];

    public override string ToString()
    {
        return $"{{Coeff: {Coeff}, Variables: [{string.Join(',', Variables)}]}}";
    }
}

internal class Program
{
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        while (true)
        {
            Console.ReadKey();
            Console.Clear();
            Process();
        }
    }

    static void Process()
    {
        double A = 0,   // x^2
                B = 0,  // xy
                C = 0,  // y^2
                D = 0,  // x
                E = 0,  // y
                F = 0;  //

        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input)) return;

        List<Block> blocks = new List<Block>();
        Block curBlock = new Block();
        (char Var, string PowCoeff) curVariable = ('\0', string.Empty);
        bool isReadingPow = false;  // Читаем ли сейчас степень

        // Пробегаем циклом по всем введённым символам.
        // В конце добавлен символ окончания строки для обнуления последнего одночлена.
        foreach (char character in input + '\0')
        {
            // Функция сохранения переменной в одночлен.
            void DocumentVariable()
            {
                if (curVariable.Var != '\0')
                {
                    curBlock.Variables[curVariable.Var] = DisplayCoeff(curVariable.PowCoeff);
                }
            }

            // Записывает отсутсвующий коэффициент.
            string DisplayCoeff(string? coeff)
            {
                return coeff switch
                {
                    "" or null => "1",
                    "-" => "-1",
                    _ => coeff
                };
            }

            switch (character)
            {
                // Читаем знак, когда одночлен пустой. (но только если переменной нет!)
                case '+' when string.IsNullOrEmpty(curBlock.Coeff) && curVariable.Var == '\0': break;
                case '-' when string.IsNullOrEmpty(curBlock.Coeff) && curVariable.Var == '\0':
                    {
                        if (character == '-') curBlock.Coeff = "-";
                        break;
                    }

                // Читаем знак в остальных случаях. Также используется нулевой символ для маркировки строки.
                // Он нужен затем, чтобы автоматически завершать последний блок.
                case '+' or '-' or '\0':
                    {
                        DocumentVariable();
                        curBlock.Coeff = DisplayCoeff(curBlock.Coeff);
                        blocks.Add(curBlock);

                        curBlock = new Block { Coeff = character == '-' ? "-" : "" };
                        curVariable = ('\0', string.Empty);
                        isReadingPow = false;
                        break;
                    }

                // Читаем цифру - если сейчас читаем степень переменной, то добавляем её в степень.
                // В противном случае, просто добавляем цифру в конец нынешнего блока.
                case '0' or '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9':
                    {
                        if (isReadingPow) curVariable.PowCoeff += character;
                        else curBlock.Coeff += character;
                        break;
                    }

                // Начинаем чтение переменной и завершаем чтение предыдущей, отправляя её в одночлен.
                case 'x' or 'y':
                    {
                        DocumentVariable();
                        curVariable = (character, string.Empty);
                        isReadingPow = false;
                        break;
                    }

                // Начинаем чтение степени переменной.
                // Если сейчас не читаем переменную,
                // Или же читаем степень, то программа выдаёт исключение.
                case '^':
                    {
                        if (curVariable.Var == '\0' || isReadingPow) throw new InvalidDataException();
                        else
                        {
                            isReadingPow = true;
                            curVariable.PowCoeff = string.Empty;
                        }
                        break;
                    }

                // Игнорируем пробелы.
                case ' ': break;

                // Незадокументированный символ.
                default: throw new InvalidDataException();
            }
        }

        // Отлично, на данном этапе имеет список переменных!
        Console.WriteLine(string.Join('\n', blocks));
        Console.WriteLine();

        // Присвоение коэффициентов переменным.
        foreach (var block in blocks)
        {
            double coeff = double.Parse(block.Coeff);
            var variables = block.Variables;

            switch (variables)
            {
                case { Count: 2 }:
                    if (variables.TryGetValue('x', out string? x) &&
                        variables.TryGetValue('y', out string? y) &&
                        x == "1" &&
                        y == "1")
                    {
                        B = coeff;
                    }
                    else throw new InvalidDataException();
                    break;

                case { Count: 1 }:
                    if (variables.TryGetValue('x', out x))
                    {
                        switch (x)
                        {
                            case "2": A = coeff; break;
                            case "1": D = coeff; break;
                            default: throw new InvalidDataException();
                        }
                    }
                    else if (variables.TryGetValue('y', out y))
                    {
                        switch (y)
                        {
                            case "2": C = coeff; break;
                            case "1": E = coeff; break;
                            default: throw new InvalidDataException();
                        }
                    }
                    break;

                case { Count: 0 }:
                    F = double.Parse(block.Coeff);
                    break;

                default: throw new InvalidDataException();
            }
        }

        // Шаг 1. Определение типа кривой.
        // 1. Квадратичная форма
        //
        // A = |A   B/2| = AC - B^2/4
        //     |B/2   C|
        //
        // 2. Дискриминант.
        // delta = B^2 - 4AC
        //
        // 3. Определитель всей матрицы
        // Delta = |A   B/2 D/2| = 1/4 * (4ACF - AE^2 - BF^2 + EDB - CD^2)
        //         |B/2 C   E/2|
        //         |D/2 E/2   F|
        // 
        // delta < 0: эллипс, мнимый эллипс, точка;
        // delta = 0: парабола, две параллельные/совпадающие прямые;
        // delta > 0: гипербола, две пересекающиеся прямые.
        //
        // Если определитель = 0, то кривая вырожденная.
        //
        double delta = B * B - 4 * A * C;
        double Delta = 0.25 * (4 * A * C * F + B * D * E - A * E * E - C * D * D - F * B * B);

        Console.WriteLine("1. delta = B^2 - 4AC");
        Console.WriteLine("Delta = 1/4 * (4ACF - AE^2 - BF^2 + EDB - CD^2)");

        Console.WriteLine(delta switch
        {
            < 0 => $"delta = {delta} < 0: эллипс, мнимый эллипс, точка",
            0 => $"delta = {delta} = 0: парабола, две параллельные/совпадающие прямые",
            _ => $"delta = {delta} > 0: гипербола, две пересекающиеся прямые"
        });
        Console.WriteLine(Delta switch
        {
            0 => $"Delta = 0: вырожденная кривая",
            _ => $"Delta = {Delta} != 0: не вырожденная кривая"
        });
        Console.WriteLine();

        // 1.5. Нахождение координат оригинального центра
        //
        double X = (2 * C * D - B * E) / delta;
        double Y = (2 * A * E - B * D) / delta;

        Console.WriteLine($"1.1. Координаты центра: ({X}, {Y})");
        Console.WriteLine();

        // 2. Чтобы убрать Bxy, поворачиваем систему координат на угол theta,
        // где cos 2theta = (A - C) / B
        // иначе, theta = 1/2 arccos (A - C) / B
        // либо, theta = 1/2 atan2 (B, A - C) 
        //
        // Новые коэффициенты после поворота:
        // A' = Acos^2 theta + Bsin theta cos theta + C sin^2 theta
        // C' = Asin^2 theta - Bsin theta cos theta + C cos^2 theta
        // D' = Dcos theta + Esin theta
        // E' = -Dsin theta + Ecos theta
        // F' = F, B' = 0
        //
        // (Получается та же кривая, только под углом!)
        // (Игнорируем повороты, если Bxy отсутствует).
        //
        double A1 = A;
        double B1 = B;
        double C1 = C;
        double D1 = D;
        double E1 = E;

        double thetaDeg = 0;
        double costheta = 1;
        double sintheta = 0;

        if (B1 != 0)
        {
            double theta = 0.5 * Math.Atan2(B, A - C);
            costheta = Math.Cos(theta);
            sintheta = Math.Sin(theta);
            double costheta2 = Math.Pow(costheta, 2);
            double sintheta2 = Math.Pow(sintheta, 2);

            A1 = A * costheta2 + B * sintheta * costheta + C * sintheta2;
            B1 = 0;
            C1 = A * sintheta2 - B * sintheta * costheta + C * costheta2;
            D1 = D * costheta + E * sintheta;
            E1 = -D * sintheta + E * costheta;
            thetaDeg = theta * 180 / Math.PI;

            Console.WriteLine("2. Чтобы избавиться от Bxy, поворачиваем систему координат.");
            Console.WriteLine($"theta = {theta}");
        }
        else
        {
            Console.WriteLine("2. Поворот не требуется, так как Bxy отсутствует.");
        }

        Console.WriteLine($"{A1}x'^2 + {B1}x'y' + {C1}y'^2 + {D1}x' + {E1}y' + {F} = 0");
        Console.WriteLine();

        double F2 = F - 0.25 * (D1 * D1 / A1 + E1 * E1 / C1);
        double aq = -F2 / A1, bq = F2 / C1;
        string type = (new { Delta, delta, aq, bq }) switch
        {
            { Delta: 0, delta: > 0 } => "Delta = 0, delta > 0: Две пересекающиеся прямые",
            { Delta: 0, delta: 0 } => "Delta = 0, delta = 0: Две параллельные/совпадающие прямые",
            { Delta: 0, delta: < 0 } => "Delta = 0, delta < 0: Точка",

            { Delta: not 0, delta: < 0, aq: > 0, bq: > 0 } => "Delta != 0, delta < 0: Эллипс",
            { Delta: not 0, delta: < 0, aq: < 0, bq: < 0 } => "Delta != 0, delta < 0: Мнимый эллипс",
            { Delta: not 0, delta: < 0 } => "Delta != 0, delta < 0: Эллипс (возможно, мнимый), либо гипербола",
            { Delta: not 0, delta: > 0 } => "Delta != 0, delta > 0: Гипербола",
            { Delta: not 0, delta: 0 } => $"Delta != 0: delta = 0: Парабола",

            _ => throw new InvalidDataException()
        };

        Console.WriteLine("3. Приведение к каноническому уравнению.");
        Console.WriteLine(type);

        (string, string) SetParams(double xo, double yo)
        {
            string xoSign = xo > 0 ? "+ " : "";
            string yoSign = yo > 0 ? "+ " : "";

            string x1 = xo != 0 ? $"(x' {xoSign}{xo})" : "x'";
            string y1 = yo != 0 ? $"(y' {yoSign}{yo})" : "y'";

            return (x1, y1);
        }

        // 3.1. A' != 0 и C' != 0 (эллипсы/гиперболы):
        // A'x'^2 + D'x' + C'y'^2 + E'y' = -F
        // (A'x'^2 + D'x' + w^2) + (C'y'^2 + E'y' + z^2) = -F + w^2 + z^2
        //
        // D' = 2 * sqrt(A') * w
        // E' = 2 * sqrt(C') * z
        //
        // w = D' / 2 * sqrt(A')
        // z = E' / 2 * sqrt(C')
        //
        // A'*(x'^2 + D'/A'x' + w^2/A) + C'*(y'^2 + E'/C'y' + z^2/C') = -F + w^2 + z^2
        // A'*(x' + w/sqrt(A'))^2 + C'*(y' + z/sqrt(C')) = -F + w^2 + z^2
        //
        // w / sqrt(A') = D' / 2sqrt(A') / sqrt(A') = D' / 2A'
        // z / sqrt(C') = E' / 2C'
        //
        // w^2 = D'^2 / 4A'
        // z^2 = E'^2 / 4C'
        //
        // A'x''^2 + C'y''^2 = -F''
        // 
        // x'' = x' + D' / 2A'
        // y'' = y' + E' / 2C'
        // F'' = F - D'^2 / 4A' - E'^2 / 4C'
        //
        // A'x''^2 + C'y''^2 = -F''
        // -A'x'''^2 - C'y''^2 = F''
        // (-A'/F'')x'''^2 - (C' / F'')y''^2 = 1
        // x'''^2/(-F''/A) - y''^2/(F''/C') = 1
        //
        string description = thetaDeg == 0 ?
                "Полученной уравнение в новой системе координат (поворот отсутствует)\n" :
                $"Полученное уравнение в повёрнутой системе координат (theta = {thetaDeg} deg):\n";

        if (A1 != 0 && C1 != 0)
        {
            char sign = Math.Sign(-F2 / C1) > 0 ? '+' : '-';
            double xc = D1 / 2 / A1, yc = E1 / 2 / C1;
            var (x2, y2) = SetParams(xc, yc);

            string x3 = $"(x * {costheta} + y * {sintheta} + {-X * costheta - Y * sintheta})";
            string y3 = $"(x * {-sintheta} + y * {costheta} + {X * sintheta - Y * costheta})";

            description += F2 == 0 ?
                $"{-A1}*{x2}^2 - {C1}*{y2}^2 = {F2}" :
                $"{x2}^2 / {-F2 / A1} {sign} {y2}^2 / {Math.Abs(F2 / C1)} = {F2 / F2}";

            description += $"\n\n3.1. Новый центр: ({-xc}, {-yc})";
            description += $"\n\n3.2. Уравнение в обратной системе координат:\n";
            description += $"{x3}^2 / {-F2 / A1} - {y3}^2 / {F2 / C1} = 1";
        }
        else
        {
            // 3.2 A' != 0 и C = 0 (парабола с осью, параллельной OY):
            // A'x'^2 + D'x' + E'y' = -F
            // (A'x'^2 + D'x' + w^2) + E'y' = -F + w^2
            //
            // D' = 2 * sqrt(A') * w
            // w = D' / 2 * sqrt(A')
            //
            // A'(x'^2 + D'/A'x' + w^2/A') = -F + w^2 - E'y'
            // A'(x' + w/sqrt(A))^2 = -F + w^2 - E'y'
            //
            // w/sqrt(A') = D / 2sqrt(A') / sqrt(A') = D' / 2A'
            // w^2 = D'^2 / 4A'
            //
            // A'(x' + D' / 2A')^2 = (-E')y' + (-F + w^2)
            // (x' + D' / 2A')^2 = (-E'/A')y' + (-F + D'^2 / 4A')/A'
            //
            // Общий вид параболы: x''^2 = 2py''
            // x'' = x' + D' / 2A' 
            // 2py'' = (-E'/A')y' + (-F + w^2) / A'
            // 2py'' = 2py' + 2pn
            //
            // 2px' = (-E'/A')y', 2pn = (-F + w^2) / A'
            // p = (-E' / A') / 2, n = (-F + w^2) / A' / 2p
            // n = (-F / A' / (-E' / A')) + (D'^2 / 4A' / A' / (-E' / A'))
            // n = (F / E') - (D'^2 / 4A'E')
            //
            // x''^2 = 2p(y' + n)
            //
            double p, xc, yc;
            if (A1 != 0 && C1 == 0)
            {
                p = -E1 / (2 * A1);
                xc = D1 / 2 / A1;
                yc = F / E1 - D1 * D1 / 4 / A1 / E1;

                var (x2, y2) = SetParams(xc, yc);
                description += $"{x2}^2 = 2*({p})*{y2}";
            }

            // 3.3 A' = 0 и C' != 0 (парабола с осью, параллельной OX):
            // C'y'^2 + E'y' + D'x' = -F
            // (C'y'^2 + E'y' + z^2) + D'x' = -F + z^2
            //
            // E' = 2 * sqrt(C') * z
            // z = E' / 2 * sqrt(C')
            //
            // C'(y'^2 + E'/C'y' + z^2/C') = -F + z^2 - D'x'
            // C'(y' + z/sqrt(C'))^2 = -F + z^2 - D'x'
            //
            // z/sqrt(C') = E' / 2sqrt(C') / sqrt(C') = E' / 2C'
            // z^2 = E'^2 / AC'
            //
            // C'(y' + E' / 2C')^2 = (-D')x' + (-F + z^2)
            // (y' + E' / 2C')^2 = (-D'/C')x' + (-F + z^2) / C'
            //
            // Общий вид параболы: y''^2 = 2px''
            // y'' = y' + E' / 2C'
            // 2px'' = (-D'/C')x' + (-F + z^2) / C'
            // 2px'' = 2px' + 2pn
            //
            // 2px' = (-D'/C')x', 2pn = (-F + z^2) / C'
            // p = (-D / C') / 2, n = (-F + z^2) / C' / 2p
            // n = (-F / C' / (-D' / C')) + (E'^2 / 4C' / C' / (-D' / C'))
            // n = (F / D') - (E'^2 / 4C'D')
            //
            // y''^2 = 2p(x' + n)
            //
            else
            {
                p = -D1 / (2 * C1);
                xc = F / D1 - E1 * E1 / 4 / C1 / D1;
                yc = E1 / 2 / C1;

                var (x2, y2) = SetParams(xc, yc);
                description += $"{y2}^2 = 2*({p})*{x2}";
            }

            if (thetaDeg != 0)
            {
                double x0 = xc * costheta - yc * sintheta;
                double y0 = xc * sintheta + yc * costheta;

                string x3 = $"(x' * {costheta} + y' * {sintheta} + {x0 * costheta + y0 * sintheta})";
                string y3 = $"(x' * {-sintheta} + y' * {costheta} + {-x0 * sintheta + y0 * costheta})";

                description += $"\n\n3.2. Уравнение в обратной системе координат:\n";
                description += $"{x3}^2 = 2*({p})*{y3}";
            }
        }
        
        Console.WriteLine(description);

        if (aq > 0 && bq > 0 && D1 * A1 == E1 * C1)
        {
            Console.WriteLine("Частный случай эллипса: окружность.");
        }
    }
}
