import { getStore } from '@edgeone/pages-blob';
import { download } from '../../site/downloads.js';

export function onRequest(context) {
  return download(context, () => getStore('town-downloads'));
}
