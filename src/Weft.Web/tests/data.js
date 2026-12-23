// Realistic answers for the API stubs in fixtures.js. Their shapes match the C# response records.
export const user = {
  id: '0193f5a2-0000-7000-8000-000000000001',
  username: 'alex',
  displayName: 'Alex P',
  isAdmin: true,
  createdAt: '2026-11-08T12:00:00Z',
  lockedUntil: null,
};

export const workspaces = [
  { id: '0193f5a2-0000-7000-8000-000000000010', name: 'Personal', kind: 'Personal', role: 'Owner', createdAt: '2026-11-08T12:00:00Z' },
  { id: '0193f5a2-0000-7000-8000-000000000011', name: 'Design team', kind: 'Team', role: 'Member', createdAt: '2026-11-09T09:00:00Z' },
];
