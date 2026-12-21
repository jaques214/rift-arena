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
