"""Построение графиков по CSV, записанному StressTesting."""

import argparse
import csv
import math
from pathlib import Path
from statistics import mean, median

import matplotlib

matplotlib.use("Agg")
from matplotlib import pyplot as plt
from matplotlib.ticker import FuncFormatter, MaxNLocator


def read_log(path):
    times, memory, cpu = [], [], []
    with path.open(encoding="utf-8-sig", newline="") as stream:
        for i, row in enumerate(csv.DictReader(stream, delimiter=";"), 1):
            ms = float(row["elapsed_ms"])
            gb = float(row["ram_gb"])
            load = float(row["cpu_percent"])
            if not (int(row["iteration"]) == i and 0 <= load <= 100
                    and 0 <= ms < math.inf and 0 < gb < math.inf):
                raise ValueError(f"Ошибка в строке {i + 1}")
            times.append(ms)
            memory.append(gb)
            cpu.append(load)
    if not times:
        raise ValueError("Журнал не содержит завершённых построений.")
    return times, memory, cpu


def chart(path, x_label, y_label, values, histogram=False):
    fig, ax = plt.subplots(figsize=(7.2, 3.9), layout="constrained")
    ax.set_xlabel(x_label, labelpad=7)
    ax.set_ylabel(y_label, labelpad=9)
    ax.set_axisbelow(True)
    ax.grid(axis="y", color="#c8c8c8", linewidth=0.6)
    ax.spines[["right", "top"]].set_visible(False)
    comma = FuncFormatter(lambda x, _: f"{x:g}".replace(".", ","))
    ax.yaxis.set_major_formatter(comma)
    if histogram:
        n = min(20, math.ceil(math.sqrt(len(values))))
        ax.hist(values, bins=n, color="#395366", edgecolor="white")
        ax.yaxis.set_major_locator(MaxNLocator(nbins=6, integer=True))
        ax.xaxis.set_major_formatter(comma)
        ax.xaxis.set_major_locator(MaxNLocator(nbins=7))
    else:
        count = len(values)
        ax.plot(range(1, count + 1), values, color="#193e56", lw=1.1,
                marker="o" if count < 40 else None, markersize=3)
        ax.margins(x=0.02, y=0.09)
        step = MaxNLocator(nbins=7, integer=True)
        ticks = [int(x) for x in step.tick_values(1, count)
                 if 1 <= x <= count and x.is_integer()]
        ax.set_xticks(ticks or [1])
    fig.savefig(path, dpi=300)
    plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("csv", nargs="?", type=Path)
    args = parser.parse_args()
    source = args.csv
    if source is None:
        folder = Path(__file__).parent / "bin/Release/net6.0-windows/results"
        source = max(folder.glob("washers-*.csv"), default=None)
    if not source or not source.is_file():
        parser.error("Укажите CSV завершённого прогона StressTesting.")
    try:
        times, memory, cpu = read_log(source)
    except (KeyError, TypeError, ValueError) as error:
        parser.error(f"Проверьте журнал {source}. {error}")
    dest = source.with_suffix("")
    dest.mkdir(exist_ok=True)
    plt.rcParams.update({"font.family": "Times New Roman", "font.size": 13})
    x = "Номер построения"
    chart(dest / "ram.png", x, "Занятая ОЗУ, ГБ", memory)
    chart(dest / "cpu.png", x, "Загрузка процессора, %", cpu)
    chart(dest / "time.png", "Время построения, мс", "Число моделей",
          times, histogram=True)
    summary = (
        f"Число моделей — {len(times)}\n"
        f"ОЗУ в начале и конце — {memory[0]:.3f} и {memory[-1]:.3f} ГБ\n"
        f"ОЗУ за весь прогон — от {min(memory):.3f} до {max(memory):.3f} ГБ\n"
        f"Загрузка ЦП в среднем — {mean(cpu):.2f} %, "
        f"максимальная — {max(cpu):.2f} %\n"
        f"Время в среднем — {mean(times):.3f} мс, "
        f"медиана — {median(times):.3f} мс\n"
        f"Время за весь прогон — от {min(times):.3f} до {max(times):.3f} мс\n"
    ).replace(".", ",")
    (dest / "summary.txt").write_text(summary, encoding="utf-8")
    print(summary, dest.resolve())


if __name__ == "__main__":
    main()
