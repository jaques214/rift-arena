import { TestBed } from '@angular/core/testing';
import type { Match } from '@models/match';

import { StandingsTableComponent } from './standings-table.component';

describe('StandingsTableComponent', () => {
  it('should list the teams in the order given, by name', () => {
    const fixture = TestBed.createComponent(StandingsTableComponent);
    const match: Match = {
      matchId: 1,
      round: 1,
      isPlayoff: false,
      teamA: { teamId: 1, name: 'Alpha', tag: 'AAA' },
      teamB: { teamId: null, name: 'Beta', tag: 'BBB' },
      winner: 'B',
    };
    fixture.componentRef.setInput('matches', [match]);
    fixture.componentRef.setInput('standings', [
      { position: 1, tag: 'BBB', played: 1, won: 1, lost: 0, points: 1 },
      { position: 2, tag: 'AAA', played: 1, won: 0, lost: 1, points: 0 },
    ]);
    fixture.detectChanges();

    const rows: HTMLTableRowElement[] = Array.from(
      fixture.nativeElement.querySelectorAll('tbody tr'),
    );
    const cells = rows.map((row) => Array.from(row.cells).map((c) => c.textContent?.trim()));
    expect(cells).toEqual([
      ['1', 'Beta BBB', '1', '1', '0', '1'],
      ['2', 'Alpha AAA', '1', '0', '1', '0'],
    ]);
  });
});
