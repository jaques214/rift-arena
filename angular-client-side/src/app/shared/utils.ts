export type FieldInput = {
  id: string;
  name: string;
  type: string;
  label: string;
  placeholder: string;
  value?: string;
  iconLabel: string;
  icon: string;
  values?: string[];
};

export type Field = {
  inputs: FieldInput[];
};

export const RANK_LIST: string[] = [
  'IRON',
  'BRONZE',
  'SILVER',
  'GOLD',
  'PLATINUM',
  'EMERALD',
  'DIAMOND',
  'MASTER',
  'GRANDMASTER',
  'CHALLENGER',
];

// CommunityDragon serves the live client's ranked emblems (Data Dragon has none).
const RANK_EMBLEMS =
  'https://raw.communitydragon.org/latest/plugins/rcp-fe-lol-static-assets/global/default/images/ranked-emblem';

export function getRankIcon(key: string) {
  let rank: string;
  switch (key) {
    case 'IRON':
      rank = `${RANK_EMBLEMS}/emblem-iron.png`;
      break;
    case 'BRONZE':
      rank = `${RANK_EMBLEMS}/emblem-bronze.png`;
      break;
    case 'SILVER':
      rank = `${RANK_EMBLEMS}/emblem-silver.png`;
      break;
    case 'GOLD':
      rank = `${RANK_EMBLEMS}/emblem-gold.png`;
      break;
    case 'PLATINUM':
      rank = `${RANK_EMBLEMS}/emblem-platinum.png`;
      break;
    case 'EMERALD':
      rank = `${RANK_EMBLEMS}/emblem-emerald.png`;
      break;
    case 'DIAMOND':
      rank = `${RANK_EMBLEMS}/emblem-diamond.png`;
      break;
    case 'MASTER':
      rank = `${RANK_EMBLEMS}/emblem-master.png`;
      break;
    case 'GRANDMASTER':
      rank = `${RANK_EMBLEMS}/emblem-grandmaster.png`;
      break;
    case 'CHALLENGER':
      rank = `${RANK_EMBLEMS}/emblem-challenger.png`;
      break;
    case 'UNRANKED':
      rank = './assets/images/image_placeholder.png';
      break;
    default:
      rank = `${RANK_EMBLEMS}/emblem-bronze.png`;
      break;
  }
  return rank;
}

// The emblems sit in the middle of a mostly transparent 1280x720 canvas, at a
// height that varies by rank: these are the rows where the visible art starts.
const EMBLEM_TOP: Record<string, number> = {
  IRON: 297,
  BRONZE: 276,
  SILVER: 248,
  GOLD: 238,
  PLATINUM: 225,
  EMERALD: 230,
  DIAMOND: 264,
  MASTER: 238,
  GRANDMASTER: 242,
  CHALLENGER: 221,
};

// How many rows of that canvas the visible art spans, from EMBLEM_TOP down.
const EMBLEM_HEIGHT: Record<string, number> = {
  IRON: 119,
  BRONZE: 153,
  SILVER: 180,
  GOLD: 215,
  PLATINUM: 221,
  EMERALD: 215,
  DIAMOND: 185,
  MASTER: 216,
  GRANDMASTER: 220,
  CHALLENGER: 238,
};

const EMBLEM_ZOOM = 4;

/** Transform that crops an 80px-wide emblem to its art, flush with the top of its box. */
export function getRankIconTransform(key: string): string {
  if (key === 'UNRANKED') return 'none';
  const top = EMBLEM_TOP[key] ?? EMBLEM_TOP['BRONZE'];
  return `translateY(${(-top * EMBLEM_ZOOM * 80) / 1280}px) scale(${EMBLEM_ZOOM})`;
}

/** Height in px of the visible art once cropped by getRankIconTransform. */
export function getRankIconHeight(key: string): number {
  if (key === 'UNRANKED') return 80;
  const height = EMBLEM_HEIGHT[key] ?? EMBLEM_HEIGHT['BRONZE'];
  return Math.ceil((height * EMBLEM_ZOOM * 80) / 1280);
}
