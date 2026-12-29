import { getStore } from '@edgeone/pages-blob';
import { stats } from '../../site/downloads.js';

export function onRequestGet() {
  return stats(() => getStore('town-downloads'));
}
