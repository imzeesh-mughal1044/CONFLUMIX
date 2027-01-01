"""Pillow-independent exports for the existing, explicitly isolated EDA scripts."""
from xml.etree.ElementTree import Element, SubElement, tostring

import numpy as np
import pygal
from pygal.graph.horizontal import HorizontalGraph

from .charts import chart, png_bytes


class PercentileBox(pygal.Box):
    """Preserve Seaborn/NumPy linear quartiles and observed 1.5-IQR whiskers.

    Pygal's default quartile convention differs, so it must not silently replace
    the statistical definition used by the previous academic figures.
    """
    @staticmethod
    def _box_points(values, mode="tukey"):
        values = np.sort(np.asarray([v for v in values if v is not None], dtype=float))
        if not len(values):
            return (0,) * 7, []
        q1, median, q3 = np.percentile(values, [25, 50, 75], method="linear")
        iqr = q3 - q1
        inside = values[(values >= q1 - 1.5 * iqr) & (values <= q3 + 1.5 * iqr)]
        low, high = min(inside[0], q1), max(inside[-1], q3)
        outliers = values[(values < low) | (values > high)]
        return tuple(float(v) for v in (values[0], low, q1, median, q3, high, values[-1])), outliers.tolist()


class HorizontalPercentileBox(HorizontalGraph, PercentileBox):
    """Use Pygal's coordinate transform, not just a configuration label."""


def boxes(groups, title, xlabel, ylabel, *, horizontal=False):
    result = chart(HorizontalPercentileBox if horizontal else PercentileBox, title, xlabel, ylabel,
                   box_mode="tukey", width=720, height=480, color="#83BFC1")
    result.show_legend = True
    result.legend_at_bottom = True
    for name, values in groups.items():
        result.add(str(name), [float(value) for value in values])
    return result


class _Svg:
    def __init__(self, value):
        self.value = value

    def render(self, **_):
        return self.value


def save_panels(path, title, figures):
    """Keep the existing combined PNG artifacts, including their provenance."""
    panels = []
    for index, figure in enumerate(figures):
        figure.uuid = f"panel{index}"
        figure.width, figure.height = 720, 480
        svg = figure.render(is_unicode=True, disable_xml_declaration=True)
        panels.append(svg.replace("<svg ", f'<svg x="{720 * index}" y="55" ', 1))
    root = Element("svg", xmlns="http://www.w3.org/2000/svg", width=str(720 * len(figures)), height="535")
    SubElement(root, "rect", width="100%", height="100%", fill="white")
    SubElement(root, "text", x="24", y="32", fill="#14201F",
               **{"font-family": "DejaVu Sans", "font-size": "18"}).text = title
    svg = tostring(root, encoding="unicode").replace("</svg>", "".join(panels) + "</svg>")
    path.write_bytes(png_bytes(_Svg(svg)))


def save_heatmap(path, frame, title):
    """Annotated co-occurrence matrix; each cell retains the actual count."""
    root = Element("svg", xmlns="http://www.w3.org/2000/svg", width="900", height="620")
    SubElement(root, "rect", width="100%", height="100%", fill="white")
    def text(x, y, value, size=16, fill="#14201F"):
        SubElement(root, "text", x=str(x), y=str(y), fill=fill,
                   **{"font-family": "DejaVu Sans", "font-size": str(size)}).text = str(value)
    for index, line in enumerate(title.splitlines()):
        text(24, 28 + index * 24, line, 18)
    maximum = max(1, float(frame.to_numpy().max()))
    size = min(120, 420 / max(frame.shape))
    for row, label in enumerate(frame.index):
        text(15, 155 + row * size, label)
        for column, column_label in enumerate(frame.columns):
            if row == 0:
                text(230 + column * size, 110, column_label, 12)
            value = float(frame.iloc[row, column])
            shade = int(245 - 140 * value / maximum)
            SubElement(root, "rect", x=str(220 + column * size), y=str(125 + row * size),
                       width=str(size), height=str(size), fill=f"rgb({shade},{min(255, shade + 35)},220)",
                       stroke="white")
            text(235 + column * size, 155 + row * size, f"{value:g}")
    text(650, 130, "Co-occurrence count", 14)
    for step in range(6):
        value = maximum * step / 5
        shade = int(245 - 140 * value / maximum)
        SubElement(root, "rect", x="650", y=str(150 + step * 40), width="30", height="40",
                   fill=f"rgb({shade},{min(255, shade + 35)},220)")
        text(690, 175 + step * 40, f"{value:g}", 14)
    path.write_bytes(png_bytes(_Svg(tostring(root, encoding="unicode"))))
