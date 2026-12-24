/**
 * Builds an element. Children that are strings become text nodes, never markup, so whatever a user
 * has typed into a name or a description is shown as it is and cannot inject anything.
 */
export function h(tag, attributes = {}, ...children) {
  const element = document.createElement(tag);
  for (const [name, value] of Object.entries(attributes)) {
    if (value === undefined || value === null || value === false) continue;
    if (name.startsWith('on')) element.addEventListener(name.slice(2), value);
    else element.setAttribute(name, value === true ? '' : value);
  }
  element.append(...children.flat().filter((child) => child !== undefined && child !== null && child !== false));
  return element;
}

/**
 * Keeps the children of a container in step with a list. An item that has not changed keeps its
 * element, so a refresh in the background never steals the focus or a text selection.
 */
export function keyedList(container, keyOf, createElement) {
  let shown = new Map();

  return (items) => {
    const next = new Map(items.map((item) => {
      const key = keyOf(item);
      const version = JSON.stringify(item);
      const existing = shown.get(key);
      return [key, existing?.version === version ? existing : { version, element: createElement(item) }];
    }));

    for (const [key, { element }] of shown) {
      if (next.get(key)?.element !== element) element.remove();
    }

    let position = container.firstElementChild;
    for (const { element } of next.values()) {
      if (element === position) position = position.nextElementSibling;
      else container.insertBefore(element, position);
    }

    shown = next;
  };
}
